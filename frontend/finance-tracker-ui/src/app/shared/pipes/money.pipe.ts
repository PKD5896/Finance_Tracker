import { Pipe, PipeTransform, inject } from '@angular/core';
import { formatCurrency, getCurrencySymbol } from '@angular/common';
import { CurrencyService } from '../../core/services/currency.service';

@Pipe({ name: 'money', standalone: true, pure: false })
export class MoneyPipe implements PipeTransform {
  private currency = inject(CurrencyService);

  transform(value: number | string | null | undefined, digitsInfo: string = '1.0-2'): string {
    if (value === null || value === undefined || value === '') return '';
    const n = typeof value === 'number' ? value : Number(value);
    if (Number.isNaN(n)) return '';
    return formatCurrency(
      n,
      this.currency.locale,
      getCurrencySymbol(this.currency.code, 'narrow', this.currency.locale),
      this.currency.code,
      digitsInfo
    );
  }
}
