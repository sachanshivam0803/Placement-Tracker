import { computed, Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { API_URL } from './api';
import { Notification } from './models';

@Injectable({ providedIn: 'root' })
export class NotificationsService {
  // Shared state so the bell in the header and any page see the same list
  readonly notifications = signal<Notification[]>([]);
  readonly unreadCount = computed(
    () => this.notifications().filter((notification) => !notification.isRead).length
  );

  constructor(private http: HttpClient) {}

  refresh() {
    this.http.get<Notification[]>(`${API_URL}/notifications`).subscribe({
      next: (notifications) => this.notifications.set(notifications),
      error: () => this.notifications.set([])
    });
  }

  clear() {
    this.notifications.set([]);
  }

  markRead(notification: Notification): Observable<void> {
    return this.http.put<void>(`${API_URL}/notifications/${notification.id}/read`, {}).pipe(
      tap(() => {
        this.notifications.update((notifications) =>
          notifications.map((item) =>
            item.id === notification.id ? { ...item, isRead: true } : item
          )
        );
      })
    );
  }

  markAllRead(): Observable<void> {
    return this.http.put<void>(`${API_URL}/notifications/read-all`, {}).pipe(
      tap(() => {
        this.notifications.update((notifications) =>
          notifications.map((item) => ({ ...item, isRead: true }))
        );
      })
    );
  }
}
