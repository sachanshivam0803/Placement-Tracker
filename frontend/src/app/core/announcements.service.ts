import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { Announcement, SaveAnnouncement } from './models';

@Injectable({ providedIn: 'root' })
export class AnnouncementsService {
  constructor(private http: HttpClient) {}

  // Admin gets every announcement; students get the active ones for them
  getAnnouncements(): Observable<Announcement[]> {
    return this.http.get<Announcement[]>(`${API_URL}/announcements`);
  }

  create(data: SaveAnnouncement): Observable<Announcement> {
    return this.http.post<Announcement>(`${API_URL}/announcements`, data);
  }

  update(announcementId: number, data: SaveAnnouncement): Observable<Announcement> {
    return this.http.put<Announcement>(`${API_URL}/announcements/${announcementId}`, data);
  }

  delete(announcementId: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/announcements/${announcementId}`);
  }
}
