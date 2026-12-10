import { Component, ElementRef, OnInit, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { ProfileService } from '../../../core/profile.service';
import { StudentProfile } from '../../../core/models';

@Component({
  selector: 'app-student-profile',
  imports: [FormsModule, RouterLink],
  templateUrl: './profile.html',
  styleUrl: './profile.css'
})
export class StudentProfilePage implements OnInit {
  profile = signal<StudentProfile | null>(null);
  loading = signal(true);
  saving = signal(false);
  uploading = signal(false);
  error = signal('');
  notice = signal('');

  // The file the student picked but has not uploaded yet
  pendingResume: File | null = null;
  resumeInput = viewChild<ElementRef<HTMLInputElement>>('resumeInput');

  // Form fields
  fullName = '';
  branch = '';
  cgpa: number | null = null;
  backlogCount: number | null = null;
  graduationYear: number | null = null;

  constructor(private profileService: ProfileService, private auth: AuthService) {}

  ngOnInit() {
    this.profileService.get().subscribe({
      next: (profile) => {
        this.profile.set(profile);
        this.fullName = profile.fullName;
        this.branch = profile.branch ?? '';
        this.cgpa = profile.cgpa;
        this.backlogCount = profile.backlogCount;
        this.graduationYear = profile.graduationYear;
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load your profile. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  submit() {
    this.error.set('');
    this.notice.set('');

    if (
      !this.fullName.trim() ||
      !this.branch.trim() ||
      this.cgpa === null ||
      this.backlogCount === null ||
      this.graduationYear === null
    ) {
      this.error.set('Please fill in every field.');
      return;
    }

    this.saving.set(true);

    this.profileService
      .update({
        fullName: this.fullName,
        branch: this.branch,
        cgpa: Number(this.cgpa),
        backlogCount: Number(this.backlogCount),
        graduationYear: Number(this.graduationYear)
      })
      .subscribe({
        next: (profile) => {
          this.profile.set(profile);
          this.auth.updateFullName(profile.fullName);
          this.notice.set('Profile updated. Eligibility checks now use these values.');
          this.saving.set(false);
        },
        error: (response) => {
          this.error.set(response.error?.message ?? 'Could not save your profile.');
          this.saving.set(false);
        }
      });
  }

  onResumeSelected(event: Event) {
    this.error.set('');
    this.notice.set('');

    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    if (!file) {
      this.pendingResume = null;
      return;
    }

    if (!file.name.toLowerCase().endsWith('.pdf')) {
      this.error.set('Please choose a PDF file.');
      this.pendingResume = null;
      input.value = '';
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.error.set('The resume must be 5 MB or smaller.');
      this.pendingResume = null;
      input.value = '';
      return;
    }

    this.pendingResume = file;
  }

  uploadResume() {
    const file = this.pendingResume;

    if (!file) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.uploading.set(true);

    this.profileService.uploadResume(file).subscribe({
      next: (profile) => {
        this.profile.set(profile);
        this.pendingResume = null;

        const input = this.resumeInput()?.nativeElement;
        if (input) {
          input.value = '';
        }

        this.uploading.set(false);
        this.notice.set('Resume uploaded. Admins can now download it.');
      },
      error: (response) => {
        this.uploading.set(false);
        this.error.set(response.error?.message ?? 'Could not upload your resume.');
      }
    });
  }
}
