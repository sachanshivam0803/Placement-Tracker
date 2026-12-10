import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

// Protects /student and /admin pages.
// Not logged in -> /login. Wrong role -> the other role's home page.
export function roleGuard(role: 'Student' | 'Admin'): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const user = auth.user();

    if (!user) {
      return router.createUrlTree(['/login']);
    }

    if (user.role === role) {
      return true;
    }

    return router.createUrlTree([user.role === 'Admin' ? '/admin' : '/student']);
  };
}
