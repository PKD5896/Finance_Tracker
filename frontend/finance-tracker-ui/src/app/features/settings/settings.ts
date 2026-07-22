import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { AuthService } from '../../core/services/auth.service';
import { ThemeService } from '../../core/services/theme.service';
import { DeleteAccountDialog } from './delete-account-dialog';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatIconModule],
  templateUrl: './settings.html'
})
export class SettingsComponent {
  auth = inject(AuthService);
  theme = inject(ThemeService);
  private dialog = inject(MatDialog);
  private router = inject(Router);

  readonly initials = () => {
    const name = this.auth.currentUser()?.name ?? '';
    return name.split(' ').map(p => p[0]).filter(Boolean).slice(0, 2).join('').toUpperCase() || '?';
  };

  openDeleteDialog() {
    const ref = this.dialog.open(DeleteAccountDialog, {
      width: '520px',
      autoFocus: 'first-tabbable',
      restoreFocus: true,
      panelClass: 'ft-dialog'
    });
    ref.afterClosed().subscribe(confirmed => {
      if (confirmed) this.router.navigate(['/auth/login']);
    });
  }
}
