import { Injectable, inject } from '@angular/core';
import { MatSnackBar, MatSnackBarConfig } from '@angular/material/snack-bar';

type Variant = 'success' | 'error' | 'info' | 'warning';

@Injectable({ providedIn: 'root' })
export class ToastService {
  private snack = inject(MatSnackBar);

  success(message: string)  { this.show(message, 'success'); }
  error(message: string)    { this.show(message, 'error');   }
  info(message: string)     { this.show(message, 'info');    }
  warning(message: string)  { this.show(message, 'warning'); }

  private show(message: string, variant: Variant) {
    const config: MatSnackBarConfig = {
      duration: variant === 'error' ? 6000 : 3500,
      horizontalPosition: 'right',
      verticalPosition: 'top',
      panelClass: [`toast-${variant}`]
    };
    this.snack.open(message, 'Dismiss', config);
  }
}
