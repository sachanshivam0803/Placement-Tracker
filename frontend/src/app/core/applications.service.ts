import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { ApplicationStatus, CreateInterview, Interview, MyApplication } from './models';

@Injectable({ providedIn: 'root' })
export class ApplicationsService {
  constructor(private http: HttpClient) {}

  apply(openingId: number): Observable<MyApplication> {
    return this.http.post<MyApplication>(`${API_URL}/openings/${openingId}/apply`, {});
  }

  getMine(): Observable<MyApplication[]> {
    return this.http.get<MyApplication[]>(`${API_URL}/applications/mine`);
  }

  updateStatus(applicationId: number, status: ApplicationStatus): Observable<unknown> {
    return this.http.put(`${API_URL}/applications/${applicationId}/status`, { status });
  }

  bulkUpdateStatus(applicationIds: number[], status: ApplicationStatus): Observable<unknown> {
    return this.http.put(`${API_URL}/applications/bulk-status`, { applicationIds, status });
  }

  withdraw(applicationId: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/applications/${applicationId}`);
  }

  // Admin schedules one interview round for an application
  scheduleInterview(applicationId: number, data: CreateInterview): Observable<Interview> {
    return this.http.post<Interview>(`${API_URL}/applications/${applicationId}/interviews`, data);
  }

  // Admin removes a scheduled interview round
  deleteInterview(interviewId: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/interviews/${interviewId}`);
  }

  // The resume endpoint needs the auth token, so the admin downloads it
  // through HttpClient (not a plain link) and we save the blob in the browser.
  downloadResume(studentId: number): Observable<Blob> {
    return this.http.get(`${API_URL}/students/${studentId}/resume`, {
      responseType: 'blob'
    });
  }
}
