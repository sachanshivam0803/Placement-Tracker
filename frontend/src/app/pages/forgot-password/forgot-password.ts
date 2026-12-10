import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-forgot-password',
  imports: [FormsModule, RouterLink],
  templateUrl: './forgot-password.html',
  styleUrl: './forgot-password.css'
})
export class ForgotPassword {
  email = '';
  loading = signal(false);
  message = signal('');
  error = signal('');
  resetToken = signal<string | null>(null);

  constructor(private auth: AuthService) {}

  submit() {
    this.message.set('');
    this.error.set('');
    this.resetToken.set(null);

    if (!this.email.trim()) {
      this.error.set('Please enter your email.');
      return;
    }

    this.loading.set(true);

    this.auth.forgotPassword(this.email.trim()).subscribe({
      next: (response) => {
        this.message.set(response.message);

        // Development builds return the token so the demo works without email
        if (response.resetToken) {
          this.resetToken.set(response.resetToken);
        }

        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not send the reset request. Is the API running?');
        this.loading.set(false);
      }
    });
  }
}
