import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { StudentProfile, UpdateProfileData } from './models';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  constructor(private http: HttpClient) {}

  get(): Observable<StudentProfile> {
    return this.http.get<StudentProfile>(`${API_URL}/profile`);
  }

  update(data: UpdateProfileData): Observable<StudentProfile> {
    return this.http.put<StudentProfile>(`${API_URL}/profile`, data);
  }

  // multipart/form-data: the browser sets the correct content type for FormData
  uploadResume(file: File): Observable<StudentProfile> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<StudentProfile>(`${API_URL}/profile/resume`, formData);
  }
}
