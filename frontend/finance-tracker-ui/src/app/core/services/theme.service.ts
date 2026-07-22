import { Injectable, signal, effect, inject, DOCUMENT } from '@angular/core';

export type ThemeMode = 'light' | 'dark';
const STORAGE_KEY = 'ft.theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private doc = inject(DOCUMENT);
  readonly mode = signal<ThemeMode>(this.resolveInitial());

  constructor() {
    effect(() => {
      const m = this.mode();
      this.doc.documentElement.dataset['theme'] = m;
      try { localStorage.setItem(STORAGE_KEY, m); } catch {}
    });
  }

  toggle() { this.mode.update(m => m === 'dark' ? 'light' : 'dark'); }
  set(m: ThemeMode) { this.mode.set(m); }

  private resolveInitial(): ThemeMode {
    try {
      const saved = localStorage.getItem(STORAGE_KEY) as ThemeMode | null;
      if (saved === 'light' || saved === 'dark') return saved;
    } catch {}
    const prefersDark = this.doc.defaultView?.matchMedia?.('(prefers-color-scheme: dark)').matches;
    return prefersDark ? 'dark' : 'light';
  }
}
