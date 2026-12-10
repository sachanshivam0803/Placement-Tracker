import { Component, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-reset-password',
  imports: [FormsModule, RouterLink],
  templateUrl: './reset-password.html',
  styleUrl: './reset-password.css'
})
export class ResetPassword implements OnInit {
  token = signal('');
  newPassword = '';
  confirmPassword = '';
  showPassword = false;
  loading = signal(false);
  message = signal('');
  error = signal('');

  constructor(private auth: AuthService, private route: ActivatedRoute) {}

  ngOnInit() {
    // The forgot-password page links here with ?token=...
    const token = this.route.snapshot.queryParamMap.get('token');
    if (token) {
      this.token.set(token);
    }
  }

  submit() {
    this.message.set('');
    this.error.set('');

    if (!this.token().trim()) {
      this.error.set('Please paste the reset token from your link.');
      return;
    }

    if (this.newPassword.length < 6) {
      this.error.set('Password must be at least 6 characters.');
      return;
    }

    if (this.newPassword !== this.confirmPassword) {
      this.error.set('The two passwords do not match.');
      return;
    }

    this.loading.set(true);

    this.auth.resetPassword(this.token().trim(), this.newPassword).subscribe({
      next: (response) => {
        this.message.set(response.message);
        this.newPassword = '';
        this.confirmPassword = '';
        this.loading.set(false);
      },
      error: (response) => {
        this.error.set(response.error?.message ?? 'Could not reset the password.');
        this.loading.set(false);
      }
    });
  }
}
