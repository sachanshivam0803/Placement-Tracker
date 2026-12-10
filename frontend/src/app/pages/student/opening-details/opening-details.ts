import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApplicationsService } from '../../../core/applications.service';
import { OpeningsService } from '../../../core/openings.service';
import { Eligibility, Opening } from '../../../core/models';

@Component({
  selector: 'app-opening-details',
  imports: [DatePipe, RouterLink],
  templateUrl: './opening-details.html',
  styleUrl: './opening-details.css'
})
export class OpeningDetails implements OnInit {
  opening = signal<Opening | null>(null);
  eligibility = signal<Eligibility | null>(null);
  applied = signal(false);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  applying = signal(false);
  downloadingDocument = signal(false);

  private openingId = 0;

  constructor(
    private route: ActivatedRoute,
    private openingsService: OpeningsService,
    private applicationsService: ApplicationsService
  ) {}

  ngOnInit() {
    this.openingId = Number(this.route.snapshot.paramMap.get('id'));
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      opening: this.openingsService.getOpening(this.openingId),
      eligibility: this.openingsService.checkEligibility(this.openingId),
      mine: this.applicationsService.getMine()
    }).subscribe({
      next: ({ opening, eligibility, mine }) => {
        this.opening.set(opening);
        this.eligibility.set(eligibility);
        this.applied.set(mine.some((application) => application.openingId === opening.id));
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load this opening.');
        this.loading.set(false);
      }
    });
  }

  isClosed(opening: Opening): boolean {
    return opening.isClosed || new Date(opening.deadline).getTime() <= Date.now();
  }

  daysLeft(opening: Opening): number {
    const ms = new Date(opening.deadline).getTime() - Date.now();
    return Math.max(0, Math.ceil(ms / 86_400_000));
  }

  downloadDocument() {
    const opening = this.opening();
    if (!opening) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.downloadingDocument.set(true);

    this.openingsService.getOpeningDocument(opening.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = opening.documentFileName ?? `opening-${opening.id}-document.pdf`;
        link.click();
        URL.revokeObjectURL(url);
        this.downloadingDocument.set(false);
        this.notice.set('Company document downloaded.');
      },
      error: () => {
        this.downloadingDocument.set(false);
        this.error.set('Could not download the company document.');
      }
    });
  }

  apply() {
    const opening = this.opening();
    if (!opening) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.applying.set(true);

    this.applicationsService.apply(opening.id).subscribe({
      next: () => {
        this.applied.set(true);
        this.applying.set(false);
        this.notice.set('Application submitted.');
      },
      error: (response) => {
        this.applying.set(false);

        // If the server refused because of eligibility, show its reasons too.
        if (response.error?.reasons) {
          this.eligibility.set({ eligible: false, reasons: response.error.reasons });
        }

        this.error.set(response.error?.message ?? 'Could not apply.');
      }
    });
  }
}
