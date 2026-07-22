import { Category, TransactionType } from './category.model';
export interface Transaction { id: string; amount: number; type: TransactionType; date: string; notes: string; category: Category; }
export interface CreateTransactionRequest { amount: number; type: TransactionType; categoryId: string; date: string; notes: string; }
export interface PagedResult<T> { items: T[]; totalCount: number; page: number; pageSize: number; totalPages: number; }
