import { Component, inject } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../../core/services/auth.service';
import { ToastService } from '../../../core/services/toast.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule, RouterLink,
    MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatProgressSpinnerModule
  ],
  templateUrl: './login.html'
})
export class LoginComponent {
  form: FormGroup;
  loading = false;
  hidePassword = true;
  private toast = inject(ToastService);
  private snack = inject(MatSnackBar);

  constructor(private fb: FormBuilder, private auth: AuthService, private router: Router) {
    this.form = this.fb.group({
      usernameOrEmail: ['', [Validators.required, Validators.minLength(3)]],
      password: ['', Validators.required]
    });
  }

  submit(force = false) {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.loading = true;
    const { usernameOrEmail, password } = this.form.value;
    this.auth.login({ usernameOrEmail: usernameOrEmail.trim(), password, force }).subscribe({
      next: () => {
        this.toast.success('Welcome back!');
        this.router.navigate(['/dashboard']);
      },
      error: (err: HttpErrorResponse) => {
        this.loading = false;
        if (err.status === 409 && err.error?.code === 'session-active') {
          const ref = this.snack.open(
            err.error?.detail ?? 'This account is already signed in on another window.',
            'Force login',
            { duration: 10000, panelClass: ['toast-warning'] }
          );
          ref.onAction().subscribe(() => this.submit(true));
        }
      }
    });
  }
}
