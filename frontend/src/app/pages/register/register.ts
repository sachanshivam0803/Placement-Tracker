import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css'
})
export class Register {
  fullName = '';
  email = '';
  password = '';
  showPassword = false;
  branch = '';
  cgpa: number | null = null;
  backlogCount: number | null = null;
  graduationYear: number | null = null;

  error = '';
  loading = false;

  constructor(private auth: AuthService, private router: Router) {}

  submit() {
    this.error = '';
    this.loading = true;

    this.auth
      .register({
        fullName: this.fullName,
        email: this.email,
        password: this.password,
        branch: this.branch,
        cgpa: Number(this.cgpa),
        backlogCount: Number(this.backlogCount),
        graduationYear: Number(this.graduationYear)
      })
      .subscribe({
        next: (user) => {
          this.auth.setUser(user);
          this.router.navigate(['/student']);
        },
        error: (response) => {
          this.error = response.error?.message ?? 'Registration failed. Is the API running?';
          this.loading = false;
        }
      });
  }
}
