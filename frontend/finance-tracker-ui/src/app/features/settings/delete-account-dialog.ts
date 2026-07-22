import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-delete-account-dialog',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatDialogModule, MatFormFieldModule, MatInputModule,
    MatButtonModule, MatIconModule, MatProgressSpinnerModule
  ],
  template: `
    <h2 mat-dialog-title class="dlg-title">
      <mat-icon class="danger-icon">warning</mat-icon>
      Delete account
    </h2>
    <mat-dialog-content class="dlg-content">
      <p class="dlg-lead">
        This will <strong>permanently delete</strong> your account and all associated data:
      </p>
      <ul class="dlg-list">
        <li><mat-icon>receipt_long</mat-icon> All transactions</li>
        <li><mat-icon>savings</mat-icon> All budgets</li>
        <li><mat-icon>category</mat-icon> Categories you created</li>
        <li><mat-icon>history</mat-icon> Login history and sessions</li>
      </ul>
      <p class="dlg-warning">This action cannot be undone.</p>

      <form [formGroup]="form" (ngSubmit)="confirm()">
        <mat-form-field appearance="outline">
          <mat-label>Enter your password to confirm</mat-label>
          <input matInput [type]="hide() ? 'password' : 'text'" formControlName="password" autocomplete="current-password">
          <button mat-icon-button matSuffix type="button" (click)="hide.set(!hide())">
            <mat-icon>{{ hide() ? 'visibility_off' : 'visibility' }}</mat-icon>
          </button>
          @if (form.controls['password'].touched && form.controls['password'].hasError('required')) {
            <mat-error>Password is required to delete your account</mat-error>
          }
        </mat-form-field>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end" class="dlg-actions">
      <button mat-stroked-button (click)="cancel()" [disabled]="loading()">Cancel</button>
      <button mat-flat-button color="warn" (click)="confirm()" [disabled]="loading() || form.invalid">
        @if (loading()) {
          <mat-spinner diameter="18" strokeWidth="3" style="display:inline-block;margin-right:.4rem;"></mat-spinner>
          Deleting...
        } @else {
          Delete my account
        }
      </button>
    </mat-dialog-actions>
  `,
  styles: [`
    .dlg-title { display: flex; align-items: center; gap: .55rem; font-weight: 700; color: var(--text); }
    .danger-icon { color: var(--danger); }
    .dlg-content { max-width: 480px; color: var(--text); }
    .dlg-lead { font-size: .95rem; margin-bottom: .85rem; color: var(--text); }
    .dlg-list { list-style: none; padding: 0; margin: 0 0 1rem; }
    .dlg-list li {
      display: flex; align-items: center; gap: .55rem;
      padding: .4rem 0; font-size: .88rem; color: var(--text-subtle);
    }
    .dlg-list mat-icon { font-size: 18px; width: 18px; height: 18px; color: var(--text-muted); }
    .dlg-warning {
      font-size: .85rem; color: var(--danger); font-weight: 600;
      padding: .65rem .85rem; background: var(--danger-soft); border-radius: 8px;
      margin-bottom: 1.25rem;
      border: 1px solid color-mix(in srgb, var(--danger) 25%, transparent);
    }
    mat-form-field { width: 100%; }
    .dlg-actions { padding: .5rem 1rem 1rem; gap: .5rem; }
  `]
})
export class DeleteAccountDialog {
  form: FormGroup;
  loading = signal(false);
  hide = signal(true);
  private auth = inject(AuthService);
  private toast = inject(ToastService);
  private ref = inject(MatDialogRef<DeleteAccountDialog>);

  constructor(fb: FormBuilder) {
    this.form = fb.group({ password: ['', Validators.required] });
  }

  cancel() { this.ref.close(false); }

  confirm() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.loading.set(true);
    this.auth.deleteAccount(this.form.value.password).subscribe({
      next: () => {
        this.toast.success('Your account has been deleted.');
        this.auth.clearSession();
        this.ref.close(true);
      },
      error: () => this.loading.set(false)
    });
  }
}
