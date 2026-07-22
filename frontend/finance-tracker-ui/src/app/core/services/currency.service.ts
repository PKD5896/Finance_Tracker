import { Injectable, signal } from '@angular/core';

export interface CurrencyConfig {
  code: string;     // ISO 4217, e.g. 'INR'
  symbol: string;   // display symbol, e.g. '₹'
  locale: string;   // BCP 47 locale, e.g. 'en-IN'
}

const DEFAULT: CurrencyConfig = { code: 'INR', symbol: '₹', locale: 'en-IN' };

@Injectable({ providedIn: 'root' })
export class CurrencyService {
  readonly config = signal<CurrencyConfig>(DEFAULT);

  get code()   { return this.config().code;   }
  get symbol() { return this.config().symbol; }
  get locale() { return this.config().locale; }

  setConfig(next: CurrencyConfig) { this.config.set(next); }
}
