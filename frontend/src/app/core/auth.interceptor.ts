import { HttpInterceptorFn } from '@angular/common/http';

// Adds "Authorization: Bearer <token>" to every request after login.
// The token is saved in sessionStorage, so each browser tab keeps its own login.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const raw = sessionStorage.getItem('placementUser');
  if (!raw) {
    return next(request);
  }

  try {
    const user = JSON.parse(raw);
    if (user?.token) {
      request = request.clone({
        setHeaders: { Authorization: `Bearer ${user.token}` }
      });
    }
  } catch {
    // Ignore a corrupted value; the API will answer 401.
  }

  return next(request);
};
