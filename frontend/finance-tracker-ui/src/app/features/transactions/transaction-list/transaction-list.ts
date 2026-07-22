import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../core/services/toast.service';
import { Transaction, PagedResult } from '../../../models/transaction.model';
import { MoneyPipe } from '../../../shared/pipes/money.pipe';

@Component({
  selector: 'app-transaction-list',
  standalone: true,
  imports: [CommonModule, RouterLink, MatIconModule, MatButtonModule, MatProgressSpinnerModule, MoneyPipe],
  templateUrl: './transaction-list.html'
})
export class TransactionListComponent implements OnInit {
  result: PagedResult<Transaction> | null = null;
  loading = true;
  page = 1;
  private toast = inject(ToastService);

  constructor(private api: ApiService) {}

  ngOnInit() { this.load(); }

  load() {
    this.loading = true;
    this.api.getTransactions(this.page).subscribe({
      next: r => { this.result = r; this.loading = false; },
      error: () => this.loading = false
    });
  }

  delete(id: string) {
    if (!confirm('Delete this transaction? This cannot be undone.')) return;
    this.api.deleteTransaction(id).subscribe({
      next: () => { this.toast.success('Transaction deleted.'); this.load(); }
    });
  }

  prevPage() { if (this.page > 1) { this.page--; this.load(); } }
  nextPage() { if (this.result && this.page < this.result.totalPages) { this.page++; this.load(); } }
}
