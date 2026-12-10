import { Component, OnInit, computed, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { AnnouncementsService } from '../../../core/announcements.service';
import { Announcement } from '../../../core/models';

@Component({
  selector: 'app-student-announcements',
  imports: [DatePipe],
  templateUrl: './announcements.html',
  styleUrl: './announcements.css'
})
export class StudentAnnouncements implements OnInit {
  announcements = signal<Announcement[]>([]);
  loading = signal(true);
  error = signal('');

  // High priority notices are shown in the yellow banner at the top
  highPriority = computed(() =>
    this.announcements().filter((announcement) => announcement.priority === 'High')
  );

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
}
