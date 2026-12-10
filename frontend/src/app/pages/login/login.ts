import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login implements OnInit {
  email = '';
  password = '';
  showPassword = false;
  error = '';
  loading = false;

  constructor(private auth: AuthService, private router: Router) {}

  ngOnInit() {
    // Already logged in (e.g. after a page refresh)? Go straight to the right home.
    const user = this.auth.user();
    if (user) {
      this.router.navigate([user.role === 'Admin' ? '/admin' : '/student']);
    }
  }

  submit() {
    this.error = '';
    this.loading = true;

    this.auth.login(this.email, this.password).subscribe({
      next: (user) => {
        this.auth.setUser(user);
        this.router.navigate([user.role === 'Admin' ? '/admin' : '/student']);
      },
      error: (response) => {
        this.error = response.error?.message ?? 'Login failed. Is the API running?';
        this.loading = false;
      }
    });
  }
}
