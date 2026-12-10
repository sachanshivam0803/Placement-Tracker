import { Component, ElementRef, OnInit, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { StudentsService } from '../../../core/students.service';
import { ImportResult, StudentRow } from '../../../core/models';

@Component({
  selector: 'app-admin-students',
  imports: [FormsModule, RouterLink],
  templateUrl: './students.html',
  styleUrl: './students.css'
})
export class AdminStudents implements OnInit {
  students = signal<StudentRow[]>([]);
  loading = signal(true);
  error = signal('');
  notice = signal('');

  selectedFile: File | null = null;
  importing = signal(false);
  downloadingTemplate = signal(false);
  importResult = signal<ImportResult | null>(null);

  fileInput = viewChild<ElementRef<HTMLInputElement>>('fileInput');

  constructor(private studentsService: StudentsService) {}

  ngOnInit() {
    this.loadStudents();
  }

  loadStudents() {
    this.loading.set(true);

    this.studentsService.getStudents().subscribe({
      next: (students) => {
        this.students.set(students);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load students. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  onFileSelected(event: Event) {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
    this.importResult.set(null);
    this.notice.set('');
    this.error.set('');
  }

  downloadTemplate() {
    this.error.set('');
    this.downloadingTemplate.set(true);

    this.studentsService.getImportTemplate().subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = 'student-import-template.csv';
        link.click();
        URL.revokeObjectURL(url);
        this.downloadingTemplate.set(false);
        this.notice.set('Template downloaded. Fill it in, then upload it here.');
      },
      error: () => {
        this.downloadingTemplate.set(false);
        this.error.set('Could not download the template.');
      }
    });
  }

  importCsv() {
    this.error.set('');
    this.notice.set('');
    this.importResult.set(null);

    if (!this.selectedFile) {
      this.error.set('Please choose a CSV file first.');
      return;
    }

    this.importing.set(true);

    this.studentsService.importCsv(this.selectedFile).subscribe({
      next: (result) => {
        this.importResult.set(result);
        this.notice.set(
          `Imported ${result.created} student${result.created === 1 ? '' : 's'}. ` +
            `${result.skipped} row${result.skipped === 1 ? '' : 's'} skipped.`
        );
        this.selectedFile = null;
        const input = this.fileInput()?.nativeElement;
        if (input) {
          input.value = '';
        }
        this.importing.set(false);
        this.loadStudents();
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not import the CSV.');
        this.importing.set(false);
      }
    });
  }
}
