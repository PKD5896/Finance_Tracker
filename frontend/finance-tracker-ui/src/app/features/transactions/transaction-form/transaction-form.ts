import { Component, OnInit, inject, computed, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { provideNativeDateAdapter } from '@angular/material/core';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../core/services/toast.service';
import { Category, TransactionType } from '../../../models/category.model';

@Component({
  selector: 'app-transaction-form',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule, RouterLink,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule,
    MatIconModule, MatDatepickerModule
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './transaction-form.html'
})
export class TransactionFormComponent implements OnInit {
  form: FormGroup;
  categories = signal<Category[]>([]);
  TransactionType = TransactionType;
  selectedType = signal<TransactionType>(TransactionType.Expense);
  loading = false;
  private toast = inject(ToastService);

  readonly filteredCategories = computed(() =>
    this.categories().filter(c => c.type === this.selectedType())
  );

  constructor(private fb: FormBuilder, private api: ApiService, private router: Router) {
    this.form = this.fb.group({
      type: [TransactionType.Expense, Validators.required],
      categoryId: ['', Validators.required],
      amount: [null, [Validators.required, Validators.min(0.01)]],
      date: [new Date(), Validators.required],
      notes: ['']
    });
  }

  ngOnInit() {
    // Always call seed (idempotent on the backend). Cheap, guarantees the
    // dropdown is populated even if registration's seed never ran.
    this.api.seedDefaultCategories().subscribe({
      next: cats => this.categories.set(cats),
      error: () => {
        this.api.getCategories().subscribe(cats => this.categories.set(cats));
      }
    });
  }

  setType(t: TransactionType) {
    this.selectedType.set(t);
    this.form.patchValue({ type: t, categoryId: '' });
  }

  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.loading = true;
    const payload = {
      ...this.form.value,
      date: (this.form.value.date as Date).toISOString().slice(0, 10)
    };
    this.api.createTransaction(payload).subscribe({
      next: () => {
        const label = this.selectedType() === TransactionType.Income ? 'Income' : 'Expense';
        this.toast.success(`${label} saved.`);
        this.router.navigate(['/transactions']);
      },
      error: () => (this.loading = false)
    });
  }
}
