import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { Applicant, CreateOpening, Eligibility, Opening, UpdateOpening } from './models';

@Injectable({ providedIn: 'root' })
export class OpeningsService {
  constructor(private http: HttpClient) {}

  getOpenings(): Observable<Opening[]> {
    return this.http.get<Opening[]>(`${API_URL}/openings`);
  }

  getOpening(openingId: number): Observable<Opening> {
    return this.http.get<Opening>(`${API_URL}/openings/${openingId}`);
  }

  checkEligibility(openingId: number): Observable<Eligibility> {
    return this.http.get<Eligibility>(`${API_URL}/openings/${openingId}/eligibility`);
  }

  createOpening(data: CreateOpening): Observable<Opening> {
    return this.http.post<Opening>(`${API_URL}/openings`, data);
  }

  updateOpening(openingId: number, data: UpdateOpening): Observable<Opening> {
    return this.http.put<Opening>(`${API_URL}/openings/${openingId}`, data);
  }

  deleteOpening(openingId: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/openings/${openingId}`);
  }

  // multipart/form-data: the browser sets the content type for FormData
  uploadOpeningDocument(openingId: number, file: File): Observable<Opening> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<Opening>(`${API_URL}/openings/${openingId}/document`, formData);
  }

  // The document endpoint needs the auth token, so download through
  // HttpClient (not a plain link) and save the blob in the browser.
  getOpeningDocument(openingId: number): Observable<Blob> {
    return this.http.get(`${API_URL}/openings/${openingId}/document`, {
      responseType: 'blob'
    });
  }

  getApplicants(openingId: number): Observable<Applicant[]> {
    return this.http.get<Applicant[]>(`${API_URL}/openings/${openingId}/applications`);
  }

  getApplicantsCsv(openingId: number): Observable<Blob> {
    return this.http.get(`${API_URL}/openings/${openingId}/applications/export`, {
      responseType: 'blob'
    });
  }
}
