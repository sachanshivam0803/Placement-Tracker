import { Component, ElementRef, OnInit, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { OpeningsService } from '../../../core/openings.service';
import { DashboardService } from '../../../core/dashboard.service';
import { CreateOpening, Dashboard, Opening, UpdateOpening } from '../../../core/models';

@Component({
  selector: 'app-admin-openings',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './admin-openings.html',
  styleUrl: './admin-openings.css'
})
export class AdminOpenings implements OnInit {
  openings = signal<Opening[]>([]);
  dashboard = signal<Dashboard | null>(null);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  saving = signal(false);

  // When set, the form edits this opening instead of creating a new one
  editingId = signal<number | null>(null);
  editingIsClosed = false;
  editingHasDocument = false;

  // The PDF the admin picked but has not uploaded yet
  pendingDocument: File | null = null;
  documentInput = viewChild<ElementRef<HTMLInputElement>>('documentInput');

  // The id of the opening whose Close/Reopen button is busy
  togglingId = signal<number | null>(null);

  // The id of the opening whose Delete button is busy
  deletingId = signal<number | null>(null);

  // Form fields
  companyName = '';
  jobTitle = '';
  description = '';
  eligibleBranch = '';
  minCgpa: number | null = null;
  maxBacklogs: number | null = null;
  graduationYear: number | null = null;
  deadline = '';

  constructor(
    private openingsService: OpeningsService,
    private dashboardService: DashboardService
  ) {}

  ngOnInit() {
    this.load();
    this.loadDashboard();
  }

  loadDashboard() {
    this.dashboardService.get().subscribe({
      next: (dashboard) => this.dashboard.set(dashboard)
      // A stats failure should not block the openings page, so we stay quiet here.
    });
  }

  isDeadlinePassed(opening: Opening): boolean {
    return new Date(opening.deadline).getTime() <= Date.now();
  }

  load() {
    this.loading.set(true);

    this.openingsService.getOpenings().subscribe({
      next: (openings) => {
        this.openings.set(openings);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load openings. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  startEdit(opening: Opening) {
    this.error.set('');
    this.notice.set('');
    this.editingId.set(opening.id);
    this.editingIsClosed = opening.isClosed;
    this.editingHasDocument = opening.hasDocument;

    // A document picked for a previous form should not leak into this edit
    this.pendingDocument = null;
    const documentInput = this.documentInput()?.nativeElement;
    if (documentInput) {
      documentInput.value = '';
    }

    this.companyName = opening.companyName;
    this.jobTitle = opening.jobTitle;
    this.description = opening.description;
    this.eligibleBranch = opening.eligibleBranch;
    this.minCgpa = opening.minCgpa;
    this.maxBacklogs = opening.maxBacklogs;
    this.graduationYear = opening.graduationYear;
    this.deadline = this.toLocalInput(opening.deadline);
  }

  cancelEdit() {
    this.editingId.set(null);
    this.resetForm();
  }

  submit() {
    this.error.set('');
    this.notice.set('');
    this.saving.set(true);

    const data: CreateOpening = {
      companyName: this.companyName,
      jobTitle: this.jobTitle,
      description: this.description,
      eligibleBranch: this.eligibleBranch,
      minCgpa: Number(this.minCgpa),
      maxBacklogs: Number(this.maxBacklogs),
      graduationYear: Number(this.graduationYear),
      // datetime-local is local time; convert it to UTC for the API
      deadline: new Date(this.deadline).toISOString()
    };

    const editingId = this.editingId();

    if (editingId !== null) {
      const update: UpdateOpening = { ...data, isClosed: this.editingIsClosed };

      this.openingsService.updateOpening(editingId, update).subscribe({
        next: (opening) => this.afterMainSave(opening, 'Opening updated.'),
        error: (response) => {
          this.saving.set(false);
          this.error.set(response.error?.message ?? 'Could not save the opening.');
        }
      });
    } else {
      this.openingsService.createOpening(data).subscribe({
        next: (opening) => this.afterMainSave(opening, 'Opening posted.'),
        error: (response) => {
          this.saving.set(false);
          this.error.set(response.error?.message ?? 'Could not post the opening.');
        }
      });
    }
  }

  onDocumentSelected(event: Event) {
    this.error.set('');
    this.notice.set('');

    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    if (!file) {
      this.pendingDocument = null;
      return;
    }

    if (!file.name.toLowerCase().endsWith('.pdf')) {
      this.error.set('Please choose a PDF file.');
      this.pendingDocument = null;
      input.value = '';
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.error.set('The document must be 5 MB or smaller.');
      this.pendingDocument = null;
      input.value = '';
      return;
    }

    this.pendingDocument = file;
  }

  // The opening is saved first, then the optional PDF is uploaded to it.
  private afterMainSave(opening: Opening, message: string) {
    const file = this.pendingDocument;

    if (!file) {
      this.afterSave(message);
      return;
    }

    this.openingsService.uploadOpeningDocument(opening.id, file).subscribe({
      next: () => this.afterSave(`${message} Document uploaded.`),
      error: (response) => {
        this.saving.set(false);

        // The opening itself was saved, so refresh the list and report the upload problem
        this.load();
        this.loadDashboard();
        this.error.set(
          `The opening was saved, but the document upload failed: ${
            response.error?.message ?? 'please try uploading again from Edit.'
          }`
        );
      }
    });
  }

  // Close or reopen an opening without touching its other fields
  toggleClosed(opening: Opening) {
    this.error.set('');
    this.notice.set('');
    this.togglingId.set(opening.id);

    const data: UpdateOpening = {
      companyName: opening.companyName,
      jobTitle: opening.jobTitle,
      description: opening.description,
      eligibleBranch: opening.eligibleBranch,
      minCgpa: opening.minCgpa,
      maxBacklogs: opening.maxBacklogs,
      graduationYear: opening.graduationYear,
      deadline: opening.deadline,
      isClosed: !opening.isClosed
    };

    this.openingsService.updateOpening(opening.id, data).subscribe({
      next: (updated) => {
        this.togglingId.set(null);
        this.notice.set(updated.isClosed ? 'Opening closed.' : 'Opening reopened.');
        this.load();
      },
      error: (response) => {
        this.togglingId.set(null);
        this.error.set(response.error?.message ?? 'Could not update the opening.');
      }
    });
  }

  // Delete is only offered for closed openings
  deleteOpening(opening: Opening) {
    this.error.set('');
    this.notice.set('');

    const applicationsNote =
      opening.applicantCount > 0
        ? ` This also deletes ${opening.applicantCount} application${opening.applicantCount === 1 ? '' : 's'} and their timelines.`
        : '';

    const confirmed = window.confirm(
      `Delete "${opening.companyName} — ${opening.jobTitle}"?${applicationsNote} This cannot be undone.`
    );

    if (!confirmed) {
      return;
    }

    this.deletingId.set(opening.id);

    this.openingsService.deleteOpening(opening.id).subscribe({
      next: () => {
        this.deletingId.set(null);

        if (this.editingId() === opening.id) {
          this.cancelEdit();
        }

        this.notice.set('Opening deleted.');
        this.load();
        this.loadDashboard();
      },
      error: (response) => {
        this.deletingId.set(null);
        this.error.set(response.error?.message ?? 'Could not delete the opening.');
      }
    });
  }

  private afterSave(message: string) {
    this.saving.set(false);
    this.editingId.set(null);
    this.resetForm();
    this.notice.set(message);
    this.load();
    this.loadDashboard();
  }

  private resetForm() {
    this.companyName = '';
    this.jobTitle = '';
    this.description = '';
    this.eligibleBranch = '';
    this.minCgpa = null;
    this.maxBacklogs = null;
    this.graduationYear = null;
    this.deadline = '';
    this.editingIsClosed = false;
    this.editingHasDocument = false;
    this.pendingDocument = null;

    const documentInput = this.documentInput()?.nativeElement;
    if (documentInput) {
      documentInput.value = '';
    }
  }

  // "2027-01-31T18:29:00Z" -> "2027-01-31T23:59" in local time for datetime-local
  private toLocalInput(utcIso: string): string {
    const date = new Date(utcIso);
    const pad = (value: number) => String(value).padStart(2, '0');

    return (
      `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
      `T${pad(date.getHours())}:${pad(date.getMinutes())}`
    );
  }
}
