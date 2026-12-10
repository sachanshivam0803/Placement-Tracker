import { Component, OnInit, computed, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApplicationsService } from '../../../core/applications.service';
import { OpeningsService } from '../../../core/openings.service';
import { Eligibility, MyApplication, Opening } from '../../../core/models';

@Component({
  selector: 'app-student-openings',
  imports: [RouterLink, DatePipe, FormsModule],
  templateUrl: './student-openings.html',
  styleUrl: './student-openings.css'
})
export class StudentOpenings implements OnInit {
  openings = signal<Opening[]>([]);
  eligibility = signal<Record<number, Eligibility>>({});
  myApplications = signal<MyApplication[]>([]);
  loaded = signal(false);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  applyingId = signal<number | null>(null);

  // Opening ids the student has already applied to
  readonly appliedOpeningIds = computed(
    () => new Set(this.myApplications().map((application) => application.openingId))
  );

  // Numbers for the summary cards at the top of the page
  readonly summary = computed(() => {
    const mine = this.myApplications();
    const applied = this.appliedOpeningIds();
    const eligibility = this.eligibility();

    const canApply = this.openings().filter(
      (opening) =>
        !this.isClosed(opening) &&
        !applied.has(opening.id) &&
        eligibility[opening.id]?.eligible === true
    );

    const nextDeadline =
      [...canApply].sort(
        (a, b) => new Date(a.deadline).getTime() - new Date(b.deadline).getTime()
      )[0] ?? null;

    return {
      applications: mine.length,
      shortlisted: mine.filter((application) => application.status === 'Shortlisted').length,
      selected: mine.filter((application) => application.status === 'Selected').length,
      canApply: canApply.length,
      nextDeadline
    };
  });

  // Filters (all client-side, the list is small)
  searchText = signal('');
  branchFilter = signal('All');
  onlyEligible = signal(false);

  readonly branchOptions = computed(() => {
    const branches = new Set(this.openings().map((opening) => opening.eligibleBranch));
    return ['All', ...Array.from(branches).sort()];
  });

  readonly filteredOpenings = computed(() => {
    const text = this.searchText().trim().toLowerCase();
    const branch = this.branchFilter();
    const onlyEligible = this.onlyEligible();
    const eligibility = this.eligibility();

    return this.openings().filter((opening) => {
      if (text) {
        const haystack =
          `${opening.companyName} ${opening.jobTitle} ${opening.description}`.toLowerCase();
        if (!haystack.includes(text)) {
          return false;
        }
      }

      if (branch !== 'All' && opening.eligibleBranch !== branch) {
        return false;
      }

      if (onlyEligible && eligibility[opening.id]?.eligible !== true) {
        return false;
      }

      return true;
    });
  });

  constructor(
    private openingsService: OpeningsService,
    private applicationsService: ApplicationsService
  ) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.loaded.set(false);
    this.error.set('');

    forkJoin({
      openings: this.openingsService.getOpenings(),
      mine: this.applicationsService.getMine()
    }).subscribe({
      next: ({ openings, mine }) => {
        this.openings.set(openings);
        this.myApplications.set(mine);

        if (openings.length === 0) {
          this.loaded.set(true);
          this.loading.set(false);
          return;
        }

        // Ask the API about every opening. Small list, so one call each is fine.
        forkJoin(
          openings.map((opening) => this.openingsService.checkEligibility(opening.id))
        ).subscribe({
          next: (results) => {
            const map: Record<number, Eligibility> = {};
            openings.forEach((opening, index) => {
              map[opening.id] = results[index];
            });
            this.eligibility.set(map);
            this.loaded.set(true);
            this.loading.set(false);
          },
          error: () => {
            this.error.set('Could not check eligibility.');
            this.loading.set(false);
          }
        });
      },
      error: () => {
        this.error.set('Could not load openings. Is the API running?');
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

  apply(openingId: number) {
    this.error.set('');
    this.notice.set('');
    this.applyingId.set(openingId);

    this.applicationsService.apply(openingId).subscribe({
      next: (application) => {
        this.myApplications.update((applications) => [...applications, application]);
        this.notice.set('Application submitted.');
        this.applyingId.set(null);
      },
      error: (response) => {
        this.applyingId.set(null);

        // If the server refused because of eligibility, show its reasons too.
        if (response.error?.reasons) {
          this.eligibility.update((map) => ({
            ...map,
            [openingId]: { eligible: false, reasons: response.error.reasons }
          }));
        }

        this.error.set(response.error?.message ?? 'Could not apply.');
      }
    });
  }
}
