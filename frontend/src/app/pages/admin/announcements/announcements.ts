import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AnnouncementsService } from '../../../core/announcements.service';
import { Announcement, AnnouncementPriority, SaveAnnouncement } from '../../../core/models';

@Component({
  selector: 'app-admin-announcements',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './announcements.html',
  styleUrl: './announcements.css'
})
export class AdminAnnouncements implements OnInit {
  announcements = signal<Announcement[]>([]);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  saving = signal(false);
  deletingId = signal<number | null>(null);

  // When set, the form edits this announcement instead of creating a new one
  editingId = signal<number | null>(null);

  title = '';
  body = '';
  priority: AnnouncementPriority = 'Normal';
  targetBranch = '';
  targetBatch: number | null = null;
  expiresOn = '';

  constructor(private announcementsService: AnnouncementsService) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);

    this.announcementsService.getAnnouncements().subscribe({
      next: (announcements) => {
        this.announcements.set(announcements);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load announcements. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  submit() {
    this.error.set('');
    this.notice.set('');

    if (!this.title.trim()) {
      this.error.set('Please enter a title.');
      return;
    }

    if (!this.body.trim()) {
      this.error.set('Please enter the announcement text.');
      return;
    }

    this.saving.set(true);

    const data: SaveAnnouncement = {
      title: this.title.trim(),
      body: this.body.trim(),
      priority: this.priority,
      targetBranch: this.targetBranch.trim(),
      targetBatch: this.targetBatch || null,
      expiresOn: this.expiresOn ? new Date(this.expiresOn).toISOString() : null
    };

    const request = this.editingId()
      ? this.announcementsService.update(this.editingId()!, data)
      : this.announcementsService.create(data);

    request.subscribe({
      next: () => {
        this.notice.set(this.editingId() ? 'Announcement updated.' : 'Announcement posted.');
        this.resetForm();
        this.saving.set(false);
        this.load();
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not save the announcement.');
        this.saving.set(false);
      }
    });
  }

  startEdit(announcement: Announcement) {
    this.error.set('');
    this.notice.set('');
    this.editingId.set(announcement.id);
    this.title = announcement.title;
    this.body = announcement.body;
    this.priority = announcement.priority;
    this.targetBranch = announcement.targetBranch ?? '';
    this.targetBatch = announcement.targetBatch;
    this.expiresOn = announcement.expiresOn ? this.toLocalInput(announcement.expiresOn) : '';
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  cancelEdit() {
    this.resetForm();
  }

  deleteAnnouncement(announcement: Announcement) {
    if (!window.confirm(`Delete "${announcement.title}"?`)) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.deletingId.set(announcement.id);

    this.announcementsService.delete(announcement.id).subscribe({
      next: () => {
        this.announcements.update((items) => items.filter((item) => item.id !== announcement.id));
        if (this.editingId() === announcement.id) {
          this.resetForm();
        }
        this.deletingId.set(null);
        this.notice.set('Announcement deleted.');
      },
      error: () => {
        this.deletingId.set(null);
        this.error.set('Could not delete the announcement.');
      }
    });
  }

  private resetForm() {
    this.editingId.set(null);
    this.title = '';
    this.body = '';
    this.priority = 'Normal';
    this.targetBranch = '';
    this.targetBatch = null;
    this.expiresOn = '';
  }

  // datetime-local inputs need "YYYY-MM-DDTHH:mm" in local time
  private toLocalInput(value: string): string {
    const date = new Date(value);
    const pad = (part: number) => part.toString().padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }
}
