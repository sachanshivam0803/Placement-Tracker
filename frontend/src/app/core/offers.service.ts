import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { Offer, SaveOffer } from './models';

@Injectable({ providedIn: 'root' })
export class OffersService {
  constructor(private http: HttpClient) {}

  // Student: every offer made to the logged-in student
  getMine(): Observable<Offer[]> {
    return this.http.get<Offer[]>(`${API_URL}/offers/mine`);
  }

  // Admin: create or update the offer for a selected application
  saveOffer(applicationId: number, data: SaveOffer): Observable<Offer> {
    return this.http.put<Offer>(`${API_URL}/applications/${applicationId}/offer`, data);
  }

  // multipart/form-data: the browser sets the content type for FormData
  uploadLetter(offerId: number, file: File): Observable<Offer> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<Offer>(`${API_URL}/offers/${offerId}/letter`, formData);
  }

  // The endpoint needs the auth token, so download through HttpClient
  downloadLetter(offerId: number): Observable<Blob> {
    return this.http.get(`${API_URL}/offers/${offerId}/letter`, {
      responseType: 'blob'
    });
  }

  accept(offerId: number): Observable<Offer> {
    return this.http.post<Offer>(`${API_URL}/offers/${offerId}/accept`, {});
  }

  decline(offerId: number): Observable<Offer> {
    return this.http.post<Offer>(`${API_URL}/offers/${offerId}/decline`, {});
  }
}
