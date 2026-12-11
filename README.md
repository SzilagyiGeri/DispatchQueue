# Dispatch Queue

A small ASP.NET Core, SQLite, and Angular application for claiming work from a shared dispatch queue.

## Prerequisites

For the recommended Docker setup:

- Docker Desktop with Docker Compose

For local development:

- .NET 11 SDK
- Node.js 22 or newer and npm 11

## Start the application

### Docker Compose (recommended)

From the repository root, build and start both the API and Angular application:

```powershell
docker compose up --build
```

- Angular application: http://localhost:4200
- API: http://localhost:8080

API errors use the `application/problem+json` format with a stable `code` extension, such as `job_not_found`, `dispatcher_not_found`, and `claim_conflict`.

The API applies EF Core migrations at startup. The SQLite database is stored at `/data/dispatchqueue.db` in the persistent `dispatchqueue-data` Docker volume.

### Local development

Run the following commands from the repository root.

Start the API in one PowerShell terminal:

```powershell
Set-Location .\backend\DispatchQueue
$env:ASPNETCORE_URLS = "http://localhost:8080"
dotnet run
```

Start Angular in a second terminal:

```powershell
Set-Location .\frontend
npm ci
npm start
```

The Angular development proxy forwards `/api` requests to `http://localhost:8080`.

## Seed data

EF Core migrations insert the following data on first startup:

Dispatchers:

| ID | Name |
| --- | --- |
| D1 | Alex |
| D2 | Sam |

Jobs:

| ID | Job | Initial owner |
| --- | --- | --- |
| J101 | Replace loading bay scanner | Unclaimed |
| J102 | Inspect damaged pallet | Unclaimed |
| J103 | Verify outbound shipment | Unclaimed |
| J104 | Check dock door sensor | Alex (D1) |

Claims are permanent for this exercise. Restarting the API preserves claims because the SQLite file is in persistent storage.

To restore the original Docker seed state, remove the Compose volume and start the application again:

```powershell
docker compose down -v
docker compose up --build
```

**Warning:** `docker compose down -v` deletes the SQLite database and all claims stored in the Compose volume.

## Reproduce a stale-queue conflict with two sessions

1. Start the application and open http://localhost:4200 in two separate browser tabs or isolated browser profiles.
2. In the first session, select Alex (D1). In the second, select Sam (D2). The selected dispatcher is stored in `sessionStorage`, so changing it in one tab does not change the other.
3. Make sure both sessions have loaded the queue while J101 is still available.
4. In Alex's session, claim J101. The API saves Alex as the owner and the first screen refreshes.
5. Leave Sam's screen untouched so it still shows J101 as available. Click Claim in Sam's session. The API returns a conflict because Alex already owns the job; the UI explains the conflict and refreshes the queue.

For a repeatable run, restore the seed state with `docker compose down -v` before starting the application.

## Tests

Run the backend integration tests from the `backend` directory:

```powershell
dotnet test --solution backend.slnx
```

The competing-claim test sends two independent HTTP requests through the API to the same job, uses SQLite, asserts one success and one conflict, and checks the final owner through a new `DbContext`. Tests use a temporary database and do not modify the Docker volume.

No Angular automated test target is configured yet; the competing-claim integration coverage is in the backend test project.

## Engineering note: claim ownership

[`ClaimRepository.cs`](./backend/DispatchQueue/Repositories/ClaimRepository.cs) performs the ownership change with a conditional database update equivalent to:

```sql
UPDATE Jobs
SET OwnerId = @dispatcherId
WHERE Id = @jobId AND OwnerId IS NULL;
```

The database, rather than an in-process lock, decides which request can change an unclaimed job. There is no explicit transaction around this single update: SQLite commits the statement when `ExecuteUpdateAsync` completes successfully.

For example, if Alex and Sam both submit a claim for J101, Alex's update can affect one row and commits `OwnerId = D1`. Sam's update then evaluates the same `OwnerId IS NULL` condition, affects zero rows, and reads the current owner. Since it is D1, Sam receives a conflict (HTTP 409). If Alex retries after losing the original response, the update affects zero rows but the subsequent owner check finds D1; the service reports the existing claim as successful (HTTP 200) without changing ownership.

An alternative considered was optimistic concurrency using a version token (`rowversion` on SQL Server, or an application-managed version column with SQLite). That approach makes concurrency conflicts explicit through a version mismatch, but requires version management and exception handling; SQL Server `rowversion` is not directly available with the selected SQLite provider. The conditional update is smaller and atomically enforces the claim transition in one statement. Its trade-off is that a zero-row update must be followed by a read to distinguish an idempotent retry from another dispatcher's claim.

This is a demo workflow: dispatcher IDs are supplied by the client and are not authenticated, as authentication is outside the assignment scope. A production follow-up would derive the dispatcher from an authenticated identity and evaluate a server database/provider if higher write throughput or multiple application instances were required.

Estimated effort: approximately 3 hours (retrospective estimate; time was not tracked separately).
