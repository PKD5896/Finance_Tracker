import { Category } from './category.model';
export interface BudgetStatus { budget: Budget; amountSpent: number; remaining: number; percentageUsed: number; isOverBudget: boolean; }
export interface Budget { id: string; category: Category; limitAmount: number; period: number; month: number; year: number; }
export interface CreateBudgetRequest { categoryId: string; limitAmount: number; period: number; month: number; year: number; }
