import { computed, Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { API_URL } from './api';

export interface AuthUser {
  id: number;
  fullName: string;
  email: string;
  role: 'Student' | 'Admin';
  token: string;
  expiresAt: string;
}

export interface RegisterData {
  fullName: string;
  email: string;
  password: string;
  branch: string;
  cgpa: number;
  backlogCount: number;
  graduationYear: number;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly storageKey = 'placementUser';

  // signal = a simple reactive value the templates can read
  readonly user = signal<AuthUser | null>(this.readStoredUser());

  readonly isLoggedIn = computed(() => this.user() !== null);

  constructor(private http: HttpClient) {}

  login(email: string, password: string) {
    return this.http.post<AuthUser>(`${API_URL}/auth/login`, { email, password });
  }

  register(data: RegisterData) {
    return this.http.post<AuthUser>(`${API_URL}/auth/register`, data);
  }

  // Asks the API for a reset token. In Development the response also includes
  // the token, so the demo works without an email server.
  forgotPassword(email: string) {
    return this.http.post<{ message: string; resetToken: string | null }>(
      `${API_URL}/auth/forgot-password`,
      { email }
    );
  }

  resetPassword(token: string, newPassword: string) {
    return this.http.post<{ message: string }>(`${API_URL}/auth/reset-password`, {
      token,
      newPassword
    });
  }

  // Called after a successful login/register.
  // sessionStorage is per-tab, so an admin tab and a student tab can stay logged in separately.
  setUser(user: AuthUser) {
    sessionStorage.setItem(this.storageKey, JSON.stringify(user));
    this.user.set(user);
  }

  logout() {
    sessionStorage.removeItem(this.storageKey);
    this.user.set(null);
  }

  // Keeps the header in sync after the student edits their profile
  updateFullName(fullName: string) {
    const current = this.user();
    if (current) {
      this.setUser({ ...current, fullName });
    }
  }

  private readStoredUser(): AuthUser | null {
    const raw = sessionStorage.getItem(this.storageKey);
    if (!raw) {
      return null;
    }

    try {
      const user = JSON.parse(raw) as AuthUser;

      // Old sessions (before JWT login) or expired tokens are treated as logged out.
      if (!user?.token || new Date(user.expiresAt).getTime() <= Date.now()) {
        sessionStorage.removeItem(this.storageKey);
        return null;
      }

      return user;
    } catch {
      sessionStorage.removeItem(this.storageKey);
      return null;
    }
  }
}
