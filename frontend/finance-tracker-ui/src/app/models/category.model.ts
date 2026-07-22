export interface Category { id: string; name: string; type: TransactionType; color: string; isDefault: boolean; }
export interface CreateCategoryRequest { name: string; type: TransactionType; color: string; }
export enum TransactionType { Income = 1, Expense = 2 }
