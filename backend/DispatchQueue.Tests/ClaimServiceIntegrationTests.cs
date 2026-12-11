using System.Net;
using DispatchQueue.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace DispatchQueue.Tests;

public sealed class ClaimServiceIntegrationTests
{
    [Fact]
    public async Task ConcurrentClaims_OnlyOneSucceedsAndOwnerIsPersisted()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var alexClient = app.CreateClient();
        using var samClient = app.CreateClient();

        var alexTask = alexClient.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = "D1" },
            cancellationToken);
        var samTask = samClient.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = "D2" },
            cancellationToken);
        var responses = await Task.WhenAll(alexTask, samTask);

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);

        var conflict = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertProblemResponseAsync(conflict, "claim_conflict", cancellationToken);

        var success = responses.Single(response => response.StatusCode == HttpStatusCode.OK);
        var successfulOwner = (await success.Content.ReadFromJsonAsync<ClaimApiResponse>(cancellationToken))?.OwnerId;

        Assert.NotNull(successfulOwner);
        await using var verification = app.CreateDbContext();
        var persistedOwner = await verification.Jobs
            .AsNoTracking()
            .Where(job => job.Id == "J101")
            .Select(job => job.OwnerId)
            .SingleAsync(cancellationToken);
        Assert.Equal(successfulOwner, persistedOwner);
    }

    [Fact]
    public async Task ClaimingAvailableJob_ReturnsSuccessAndPersistsOwner()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = "D1" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var verification = app.CreateDbContext();
        Assert.Equal("D1", await verification.Jobs
            .AsNoTracking()
            .Where(job => job.Id == "J101")
            .Select(job => job.OwnerId)
            .SingleAsync(cancellationToken));
    }

    [Fact]
    public async Task RepeatingClaimByOwner_IsIdempotent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var firstResponse = await client.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = "D1" },
            cancellationToken);
        var retryResponse = await client.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = "D1" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retryResponse.StatusCode);
        var retry = await retryResponse.Content.ReadFromJsonAsync<ClaimApiResponse>(cancellationToken);
        Assert.Equal("alreadyClaimed", retry?.Outcome);

        await using var verification = app.CreateDbContext();
        var persistedOwner = await verification.Jobs
            .AsNoTracking()
            .Where(job => job.Id == "J101")
            .Select(job => job.OwnerId)
            .SingleAsync(cancellationToken);
        Assert.Equal("D1", persistedOwner);
    }

    [Fact]
    public async Task ClaimingAnotherDispatchersJob_ReturnsConflictAndPreservesOwner()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/jobs/J104/claim",
            new { dispatcherId = "D2" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await AssertProblemResponseAsync(response, "claim_conflict", cancellationToken);
        await using var verification = app.CreateDbContext();
        Assert.Equal("D1", await verification.Jobs
            .AsNoTracking()
            .Where(job => job.Id == "J104")
            .Select(job => job.OwnerId)
            .SingleAsync(cancellationToken));
    }

    [Fact]
    public async Task ClaimingMissingJob_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/jobs/does-not-exist/claim",
            new { dispatcherId = "D1" },
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemResponseAsync(response, "job_not_found", cancellationToken);
    }

    [Fact]
    public async Task ClaimingWithoutDispatcher_ReturnsProblemDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/jobs/J101/claim",
            new { dispatcherId = (string?)null },
            cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertProblemResponseAsync(response, "invalid_request", cancellationToken);
    }

    [Fact]
    public async Task GettingClaimedJobsForMissingDispatcher_ReturnsProblemDetails()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var app = await TestApplication.CreateAsync(cancellationToken);
        using var client = app.CreateClient();

        var response = await client.GetAsync("/api/jobs/claimed/does-not-exist", cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertProblemResponseAsync(response, "dispatcher_not_found", cancellationToken);
    }

    private static async Task AssertProblemResponseAsync(
        HttpResponseMessage response,
        string expectedCode,
        CancellationToken cancellationToken)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        Assert.Equal(expectedCode, problem?.Extensions["code"]?.ToString());
    }

    private sealed record ClaimApiResponse(string Outcome, string JobId, string? OwnerId);

    private sealed class TestApplication : IDisposable
    {
        private readonly string _databasePath;
        private readonly string _connectionString;
        private readonly WebApplicationFactory<Program> _factory;

        private TestApplication(string databasePath, string connectionString)
        {
            _databasePath = databasePath;
            _connectionString = connectionString;
            _factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<AppDbContext>();
                        services.RemoveAll<DbContextOptions<AppDbContext>>();
                        services.AddDbContext<AppDbContext>(options =>
                            options.UseSqlite(_connectionString));
                    }));
        }

        public static async Task<TestApplication> CreateAsync(CancellationToken cancellationToken)
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"dispatchqueue-{Guid.NewGuid():N}.db");
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                DefaultTimeout = 30,
                Pooling = false
            }.ToString();
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connectionString)
                .Options;

            await using (var setup = new AppDbContext(options))
            {
                await setup.Database.MigrateAsync(cancellationToken);
            }

            return new TestApplication(databasePath, connectionString);
        }

        public HttpClient CreateClient() => _factory.CreateClient();

        public AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connectionString)
                .Options;
            return new AppDbContext(options);
        }

        public void Dispose()
        {
            _factory.Dispose();
            SqliteConnection.ClearAllPools();
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
    }
}
