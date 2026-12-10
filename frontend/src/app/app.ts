import { Component, effect } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { NotificationsService } from './core/notifications.service';
import { Notification } from './core/models';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, DatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  showNotifications = false;

  constructor(
    public auth: AuthService,
    public notifications: NotificationsService,
    private router: Router
  ) {
    // Load the bell again whenever the logged-in user changes
    effect(() => {
      const user = this.auth.user();
      this.showNotifications = false;

      if (user) {
        this.notifications.refresh();
      } else {
        this.notifications.clear();
      }
    });
  }

  toggleNotifications() {
    this.showNotifications = !this.showNotifications;
  }

  openNotification(notification: Notification) {
    if (!notification.isRead) {
      this.notifications.markRead(notification).subscribe();
    }

    this.showNotifications = false;

    if (notification.link) {
      this.router.navigateByUrl(notification.link);
    }
  }

  markAllRead() {
    this.notifications.markAllRead().subscribe();
  }

  logout() {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
