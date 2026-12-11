import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ClaimResponse, Dispatcher, Job } from '../models/dispatch.models';

@Injectable({ providedIn: 'root' })
export class JobService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api';

  getDispatchers(): Observable<Dispatcher[]> {
    return this.http.get<Dispatcher[]>(`${this.apiUrl}/dispatchers`);
  }

  getAvailableJobs(): Observable<Job[]> {
    return this.http.get<Job[]>(`${this.apiUrl}/jobs/available`);
  }

  getClaimedJobs(dispatcherId: string): Observable<Job[]> {
    return this.http.get<Job[]>(`${this.apiUrl}/jobs/claimed/${encodeURIComponent(dispatcherId)}`);
  }

  claimJob(jobId: string, dispatcherId: string): Observable<ClaimResponse> {
    return this.http.post<ClaimResponse>(`${this.apiUrl}/jobs/${encodeURIComponent(jobId)}/claim`, {
      dispatcherId,
    });
  }
}
