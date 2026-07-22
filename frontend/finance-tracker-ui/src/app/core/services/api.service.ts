import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Transaction, CreateTransactionRequest, PagedResult } from '../../models/transaction.model';
import { Category, CreateCategoryRequest } from '../../models/category.model';
import { BudgetStatus, CreateBudgetRequest } from '../../models/budget.model';
import { DashboardSummary, Forecast } from '../../models/dashboard.model';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly base = environment.apiUrl;
  constructor(private http: HttpClient) {}

  // Transactions
  getTransactions(page = 1, pageSize = 20, month?: number, year?: number, categoryId?: string) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (month) params = params.set('month', month);
    if (year) params = params.set('year', year);
    if (categoryId) params = params.set('categoryId', categoryId);
    return this.http.get<PagedResult<Transaction>>(`${this.base}/transactions`, { params });
  }
  createTransaction(req: CreateTransactionRequest) {
    return this.http.post<Transaction>(`${this.base}/transactions`, req);
  }
  updateTransaction(id: string, req: Partial<CreateTransactionRequest>) {
    return this.http.put<Transaction>(`${this.base}/transactions/${id}`, req);
  }
  deleteTransaction(id: string) {
    return this.http.delete(`${this.base}/transactions/${id}`);
  }

  // Categories
  getCategories() { return this.http.get<Category[]>(`${this.base}/categories`); }
  seedDefaultCategories() { return this.http.post<Category[]>(`${this.base}/categories/seed-defaults`, {}); }
  createCategory(req: CreateCategoryRequest) { return this.http.post<Category>(`${this.base}/categories`, req); }
  deleteCategory(id: string) { return this.http.delete(`${this.base}/categories/${id}`); }

  // Budgets
  getBudgetStatus(month?: number, year?: number) {
    let params = new HttpParams();
    if (month) params = params.set('month', month);
    if (year) params = params.set('year', year);
    return this.http.get<BudgetStatus[]>(`${this.base}/budgets`, { params });
  }
  createBudget(req: CreateBudgetRequest) { return this.http.post<BudgetStatus>(`${this.base}/budgets`, req); }
  deleteBudget(id: string) { return this.http.delete(`${this.base}/budgets/${id}`); }

  // Dashboard
  getDashboard(month?: number, year?: number) {
    let params = new HttpParams();
    if (month) params = params.set('month', month);
    if (year) params = params.set('year', year);
    return this.http.get<DashboardSummary>(`${this.base}/dashboard/summary`, { params });
  }

  // Forecast
  getForecast() { return this.http.get<Forecast>(`${this.base}/forecast`); }
}
