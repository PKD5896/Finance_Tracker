import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ApiService } from '../../core/services/api.service';
import { ToastService } from '../../core/services/toast.service';
import { BudgetStatus } from '../../models/budget.model';
import { Category, TransactionType } from '../../models/category.model';
import { MoneyPipe } from '../../shared/pipes/money.pipe';

@Component({
  selector: 'app-budgets',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule,
    MoneyPipe
  ],
  templateUrl: './budgets.html'
})
export class BudgetsComponent implements OnInit {
  statuses: BudgetStatus[] = [];
  categories: Category[] = [];
  form: FormGroup;
  showForm = false;
  now = new Date();
  private toast = inject(ToastService);

  constructor(private api: ApiService, private fb: FormBuilder) {
    this.form = this.fb.group({
      categoryId: ['', Validators.required],
      limitAmount: [null, [Validators.required, Validators.min(1)]],
      period: [1],
      month: [this.now.getMonth() + 1],
      year: [this.now.getFullYear()]
    });
  }

  ngOnInit() {
    this.load();
    this.api.seedDefaultCategories().subscribe({
      next: cats => (this.categories = cats.filter(c => c.type === TransactionType.Expense)),
      error: () => {
        this.api.getCategories().subscribe(cats =>
          this.categories = cats.filter(c => c.type === TransactionType.Expense)
        );
      }
    });
  }

  load() { this.api.getBudgetStatus().subscribe(s => this.statuses = s); }

  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.api.createBudget(this.form.value).subscribe({
      next: () => {
        this.toast.success('Budget created.');
        this.showForm = false;
        this.form.reset({ period: 1, month: this.now.getMonth() + 1, year: this.now.getFullYear() });
        this.load();
      }
    });
  }

  delete(id: string) {
    if (!confirm('Delete this budget?')) return;
    this.api.deleteBudget(id).subscribe({
      next: () => { this.toast.success('Budget deleted.'); this.load(); }
    });
  }

  progressClass(pct: number): string {
    if (pct >= 100) return 'over';
    if (pct >= 80)  return 'warn';
    return '';
  }
}
