import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_URL } from './api';
import { ImportResult, StudentRow } from './models';

@Injectable({ providedIn: 'root' })
export class StudentsService {
  constructor(private http: HttpClient) {}

  getStudents(): Observable<StudentRow[]> {
    return this.http.get<StudentRow[]>(`${API_URL}/admin/students`);
  }

  // Returns the CSV file as a blob so the browser can download it
  getImportTemplate(): Observable<Blob> {
    return this.http.get(`${API_URL}/admin/students/import-template`, {
      responseType: 'blob'
    });
  }

  importCsv(file: File): Observable<ImportResult> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ImportResult>(`${API_URL}/admin/students/import`, formData);
  }
}
