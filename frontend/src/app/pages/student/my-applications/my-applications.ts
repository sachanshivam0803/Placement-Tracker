import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApplicationsService } from '../../../core/applications.service';
import { MyApplication } from '../../../core/models';

@Component({
  selector: 'app-my-applications',
  imports: [RouterLink, DatePipe],
  templateUrl: './my-applications.html',
  styleUrl: './my-applications.css'
})
export class MyApplications implements OnInit {
  applications = signal<MyApplication[]>([]);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  confirmingId = signal<number | null>(null);
  withdrawingId = signal<number | null>(null);

  constructor(private applicationsService: ApplicationsService) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);

    this.applicationsService.getMine().subscribe({
      next: (applications) => {
        this.applications.set(applications);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load your applications. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  startWithdraw(applicationId: number) {
    this.error.set('');
    this.notice.set('');
    this.confirmingId.set(applicationId);
  }

  cancelWithdraw() {
    this.confirmingId.set(null);
  }

  withdraw(application: MyApplication) {
    this.error.set('');
    this.notice.set('');
    this.withdrawingId.set(application.id);

    this.applicationsService.withdraw(application.id).subscribe({
      next: () => {
        this.applications.update((applications) =>
          applications.filter((item) => item.id !== application.id)
        );
        this.confirmingId.set(null);
        this.withdrawingId.set(null);
        this.notice.set(`Withdrew from ${application.companyName} · ${application.jobTitle}.`);
      },
      error: (response) => {
        this.withdrawingId.set(null);
        this.error.set(response.error?.message ?? 'Could not withdraw this application.');
      }
    });
  }
}
