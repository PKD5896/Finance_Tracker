import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../services/toast.service';
import { AuthService } from '../services/auth.service';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);
  const router = inject(Router);
  const auth = inject(AuthService);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      const skipToast = req.headers.has('X-Skip-Error-Toast');
      const message = extractMessage(err);

      if (err.status === 401 && !req.url.includes('/auth/')) {
        auth.clearSession();
        router.navigate(['/auth/login']);
        toast.warning('Your session has expired. Please sign in again.');
      } else if (!skipToast) {
        toast.error(message);
      }

      return throwError(() => err);
    })
  );
};

function extractMessage(err: HttpErrorResponse): string {
  if (err.status === 0)   return 'Cannot reach the server. Check your connection.';
  if (err.error?.detail)  return err.error.detail;
  if (err.error?.title)   return err.error.title;
  if (typeof err.error === 'string' && err.error.trim()) return err.error;
  if (err.status === 401) return 'Invalid credentials.';
  if (err.status === 403) return 'You do not have permission to perform this action.';
  if (err.status === 404) return 'Resource not found.';
  if (err.status === 409) return err.error?.detail ?? 'Conflict with existing data.';
  if (err.status >= 500)  return 'Something went wrong on our side. Please try again.';
  return err.message ?? 'Unexpected error.';
}
