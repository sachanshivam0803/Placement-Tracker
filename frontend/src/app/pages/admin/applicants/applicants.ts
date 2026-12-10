import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApplicationsService } from '../../../core/applications.service';
import { OffersService } from '../../../core/offers.service';
import { OpeningsService } from '../../../core/openings.service';
import {
  Applicant,
  ApplicationStatus,
  CreateInterview,
  Interview,
  Offer,
  Opening,
  SaveOffer
} from '../../../core/models';

@Component({
  selector: 'app-applicants',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './applicants.html',
  styleUrl: './applicants.css'
})
export class Applicants implements OnInit {
  openingId = 0;
  opening = signal<Opening | null>(null);
  applicants = signal<Applicant[]>([]);
  drafts = signal<Record<number, ApplicationStatus>>({});
  loading = signal(true);
  error = signal('');
  notice = signal('');
  savingId = signal<number | null>(null);
  exporting = signal(false);
  downloadingId = signal<number | null>(null);

  // Bulk selection: only applications that can still move are selectable
  selectedIds = signal<Set<number>>(new Set());
  bulkStatus = signal<ApplicationStatus>('Shortlisted');
  bulkSaving = signal(false);

  // Interview scheduling: one applicant's panel is open at a time
  expandedId = signal<number | null>(null);
  interviewForm = signal<CreateInterview>(this.emptyInterviewForm());
  scheduling = signal(false);
  removingInterviewId = signal<number | null>(null);

  // Offer management: one applicant's offer panel is open at a time
  offerExpandedId = signal<number | null>(null);
  offerForm = signal<SaveOffer>(this.emptyOfferForm());
  savingOffer = signal(false);
  uploadingOfferId = signal<number | null>(null);
  downloadingOfferId = signal<number | null>(null);
  pendingOfferLetter: File | null = null;

  constructor(
    private route: ActivatedRoute,
    private openingsService: OpeningsService,
    private applicationsService: ApplicationsService,
    private offersService: OffersService
  ) {}

  ngOnInit() {
    this.openingId = Number(this.route.snapshot.paramMap.get('id'));

    this.openingsService.getOpenings().subscribe({
      next: (openings) => {
        this.opening.set(openings.find((opening) => opening.id === this.openingId) ?? null);
      }
    });

    this.loadApplicants();
  }

  loadApplicants() {
    this.loading.set(true);

    this.openingsService.getApplicants(this.openingId).subscribe({
      next: (applicants) => {
        this.applicants.set(applicants);
        this.selectedIds.set(new Set());

        const drafts: Record<number, ApplicationStatus> = {};
        applicants.forEach((applicant) => {
          drafts[applicant.applicationId] = applicant.status;
        });
        this.drafts.set(drafts);

        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load applicants.');
        this.loading.set(false);
      }
    });
  }

  setDraft(applicationId: number, status: string) {
    this.drafts.update((drafts) => ({
      ...drafts,
      [applicationId]: status as ApplicationStatus
    }));
  }

  // Only valid moves are offered:
  // Applied -> Shortlisted/Interview/Selected/Rejected
  // Shortlisted -> Interview/Selected/Rejected
  // Interview -> Selected/Rejected
  nextStatuses(current: ApplicationStatus): ApplicationStatus[] {
    switch (current) {
      case 'Applied':
        return ['Applied', 'Shortlisted', 'Interview', 'Selected', 'Rejected'];
      case 'Shortlisted':
        return ['Shortlisted', 'Interview', 'Selected', 'Rejected'];
      case 'Interview':
        return ['Interview', 'Selected', 'Rejected'];
      default:
        return [current];
    }
  }

  isFinal(status: ApplicationStatus): boolean {
    return status === 'Selected' || status === 'Rejected';
  }

  // --- Bulk selection helpers ---

  selectableApplicants(): Applicant[] {
    return this.applicants().filter((applicant) => !this.isFinal(applicant.status));
  }

  isSelected(applicationId: number): boolean {
    return this.selectedIds().has(applicationId);
  }

  toggleSelect(applicationId: number, checked: boolean) {
    this.selectedIds.update((ids) => {
      const next = new Set(ids);
      if (checked) {
        next.add(applicationId);
      } else {
        next.delete(applicationId);
      }
      return next;
    });
  }

  allSelectableSelected(): boolean {
    const selectable = this.selectableApplicants();
    return selectable.length > 0 && selectable.every((applicant) => this.selectedIds().has(applicant.applicationId));
  }

  toggleSelectAll(checked: boolean) {
    this.selectedIds.set(
      checked
        ? new Set(this.selectableApplicants().map((applicant) => applicant.applicationId))
        : new Set()
    );
  }

  clearSelection() {
    this.selectedIds.set(new Set());
  }

  bulkApply() {
    const ids = Array.from(this.selectedIds());
    if (ids.length === 0) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.bulkSaving.set(true);

    const status = this.bulkStatus();

    this.applicationsService.bulkUpdateStatus(ids, status).subscribe({
      next: () => {
        this.applicants.update((applicants) =>
          applicants.map((applicant) =>
            ids.includes(applicant.applicationId) ? { ...applicant, status } : applicant
          )
        );

        this.drafts.update((drafts) => {
          const next = { ...drafts };
          ids.forEach((id) => {
            if (next[id] !== undefined) {
              next[id] = status;
            }
          });
          return next;
        });

        this.notice.set(
          `Updated ${ids.length} application${ids.length === 1 ? '' : 's'} to ${status}.`
        );
        this.selectedIds.set(new Set());
        this.bulkSaving.set(false);
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not update the selected applications.');
        this.bulkSaving.set(false);
      }
    });
  }

  exportCsv() {
    this.error.set('');
    this.notice.set('');
    this.exporting.set(true);

    this.openingsService.getApplicantsCsv(this.openingId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `applicants-opening-${this.openingId}.csv`;
        link.click();
        URL.revokeObjectURL(url);
        this.exporting.set(false);
        this.notice.set('CSV downloaded.');
      },
      error: () => {
        this.exporting.set(false);
        this.error.set('Could not export applicants.');
      }
    });
  }

  downloadResume(applicant: Applicant) {
    this.error.set('');
    this.notice.set('');
    this.downloadingId.set(applicant.studentId);

    this.applicationsService.downloadResume(applicant.studentId).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `resume-${applicant.studentName.replace(/\s+/g, '-').toLowerCase()}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
        this.downloadingId.set(null);
        this.notice.set('Resume downloaded.');
      },
      error: () => {
        this.downloadingId.set(null);
        this.error.set('Could not download the resume.');
      }
    });
  }

  // --- Interview scheduling ---

  toggleInterviews(applicationId: number) {
    if (this.expandedId() === applicationId) {
      this.expandedId.set(null);
      return;
    }

    this.expandedId.set(applicationId);
    this.interviewForm.set(this.emptyInterviewForm());
  }

  setInterviewField(field: keyof CreateInterview, value: string) {
    this.interviewForm.update((form) => ({ ...form, [field]: value }));
  }

  scheduleInterview(applicant: Applicant) {
    const form = this.interviewForm();
    this.error.set('');
    this.notice.set('');

    if (!form.roundName.trim()) {
      this.error.set('Please enter the interview round.');
      return;
    }

    if (!form.scheduledAt) {
      this.error.set('Please choose the interview date and time.');
      return;
    }

    this.scheduling.set(true);

    const data: CreateInterview = {
      ...form,
      roundName: form.roundName.trim(),
      scheduledAt: new Date(form.scheduledAt).toISOString(),
      venueOrLink: form.venueOrLink.trim(),
      notes: form.notes.trim()
    };

    this.applicationsService.scheduleInterview(applicant.applicationId, data).subscribe({
      next: (interview) => {
        // Scheduling the first round also moves the student to Interview
        const movedToInterview =
          applicant.status === 'Applied' || applicant.status === 'Shortlisted';

        this.applicants.update((applicants) =>
          applicants.map((item) =>
            item.applicationId === applicant.applicationId
              ? {
                  ...item,
                  status: movedToInterview ? 'Interview' : item.status,
                  interviews: [...item.interviews, interview]
                }
              : item
          )
        );

        if (movedToInterview) {
          this.drafts.update((drafts) => ({
            ...drafts,
            [applicant.applicationId]: 'Interview'
          }));
        }

        this.notice.set(`${interview.roundName} round scheduled for ${applicant.studentName}.`);
        this.interviewForm.set(this.emptyInterviewForm());
        this.scheduling.set(false);
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not schedule the interview.');
        this.scheduling.set(false);
      }
    });
  }

  deleteInterview(applicant: Applicant, interview: Interview) {
    this.error.set('');
    this.notice.set('');
    this.removingInterviewId.set(interview.id);

    this.applicationsService.deleteInterview(interview.id).subscribe({
      next: () => {
        this.applicants.update((applicants) =>
          applicants.map((item) =>
            item.applicationId === applicant.applicationId
              ? {
                  ...item,
                  interviews: item.interviews.filter((round) => round.id !== interview.id)
                }
              : item
          )
        );

        this.notice.set(`${interview.roundName} round removed.`);
        this.removingInterviewId.set(null);
      },
      error: () => {
        this.error.set('Could not remove the interview.');
        this.removingInterviewId.set(null);
      }
    });
  }

  // --- Offer management ---

  toggleOffer(applicant: Applicant) {
    if (this.offerExpandedId() === applicant.applicationId) {
      this.offerExpandedId.set(null);
      return;
    }

    this.offerExpandedId.set(applicant.applicationId);
    this.pendingOfferLetter = null;
    this.error.set('');
    this.notice.set('');

    if (applicant.offer) {
      this.offerForm.set({
        package: applicant.offer.package,
        role: applicant.offer.role,
        location: applicant.offer.location,
        joiningDate: this.toLocalInput(applicant.offer.joiningDate),
        responseDeadline: this.toLocalInput(applicant.offer.responseDeadline)
      });
    } else {
      this.offerForm.set(this.emptyOfferForm());
    }
  }

  setOfferField(field: keyof SaveOffer, value: string) {
    this.offerForm.update((form) => ({
      ...form,
      [field]: field === 'package' ? Number(value) : value
    }));
  }

  onOfferLetterSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    this.pendingOfferLetter = input.files?.[0] ?? null;
    this.error.set('');
    this.notice.set('');
  }

  saveOffer(applicant: Applicant) {
    const form = this.offerForm();
    this.error.set('');
    this.notice.set('');

    if (form.package <= 0) {
      this.error.set('Please enter the annual package.');
      return;
    }

    if (!form.role.trim()) {
      this.error.set('Please enter the offered role.');
      return;
    }

    if (!form.location.trim()) {
      this.error.set('Please enter the job location.');
      return;
    }

    if (!form.joiningDate || !form.responseDeadline) {
      this.error.set('Please choose the joining date and response deadline.');
      return;
    }

    this.savingOffer.set(true);

    const data: SaveOffer = {
      package: form.package,
      role: form.role.trim(),
      location: form.location.trim(),
      joiningDate: new Date(form.joiningDate).toISOString(),
      responseDeadline: new Date(form.responseDeadline).toISOString()
    };

    this.offersService.saveOffer(applicant.applicationId, data).subscribe({
      next: (offer) => {
        this.setApplicantOffer(applicant.applicationId, offer);
        this.savingOffer.set(false);

        if (this.pendingOfferLetter) {
          const file = this.pendingOfferLetter;
          this.pendingOfferLetter = null;
          this.uploadOfferLetter(offer, file);
        } else {
          this.notice.set(`Offer saved for ${applicant.studentName}.`);
        }
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not save the offer.');
        this.savingOffer.set(false);
      }
    });
  }

  uploadOfferLetter(offer: Offer, file: File) {
    this.uploadingOfferId.set(offer.id);

    this.offersService.uploadLetter(offer.id, file).subscribe({
      next: (updated) => {
        this.setApplicantOffer(updated.applicationId, updated);
        this.uploadingOfferId.set(null);
        this.notice.set('Offer saved and letter uploaded.');
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Offer saved, but the letter could not be uploaded.');
        this.uploadingOfferId.set(null);
      }
    });
  }

  downloadOfferLetter(offer: Offer) {
    this.error.set('');
    this.notice.set('');
    this.downloadingOfferId.set(offer.id);

    this.offersService.downloadLetter(offer.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = offer.letterFileName ?? `offer-letter-${offer.id}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
        this.downloadingOfferId.set(null);
        this.notice.set('Offer letter downloaded.');
      },
      error: () => {
        this.downloadingOfferId.set(null);
        this.error.set('Could not download the offer letter.');
      }
    });
  }

  private setApplicantOffer(applicationId: number, offer: Offer) {
    this.applicants.update((applicants) =>
      applicants.map((item) =>
        item.applicationId === applicationId ? { ...item, offer } : item
      )
    );
  }

  private emptyOfferForm(): SaveOffer {
    return {
      package: 0,
      role: this.opening()?.jobTitle ?? '',
      location: '',
      joiningDate: '',
      responseDeadline: ''
    };
  }

  // datetime-local inputs need "YYYY-MM-DDTHH:mm" in local time
  private toLocalInput(value: string): string {
    const date = new Date(value);
    const pad = (part: number) => part.toString().padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  }

  private emptyInterviewForm(): CreateInterview {
    return {
      roundName: 'Technical',
      scheduledAt: '',
      mode: 'Online',
      venueOrLink: '',
      notes: ''
    };
  }

  save(applicationId: number) {
    this.error.set('');
    this.notice.set('');
    this.savingId.set(applicationId);

    this.applicationsService.updateStatus(applicationId, this.drafts()[applicationId]).subscribe({
      next: () => {
        this.applicants.update((applicants) =>
          applicants.map((applicant) =>
            applicant.applicationId === applicationId
              ? { ...applicant, status: this.drafts()[applicationId] }
              : applicant
          )
        );

        // Final states can no longer be selected in bulk
        if (this.isFinal(this.drafts()[applicationId])) {
          this.selectedIds.update((ids) => {
            const next = new Set(ids);
            next.delete(applicationId);
            return next;
          });
        }

        this.notice.set('Status updated.');
        this.savingId.set(null);
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not update the status.');
        this.savingId.set(null);
      }
    });
  }
}
