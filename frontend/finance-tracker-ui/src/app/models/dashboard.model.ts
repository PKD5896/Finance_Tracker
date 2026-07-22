import { BudgetStatus } from './budget.model';

export interface DashboardSummary {
  totalIncome: number;
  totalExpenses: number;
  netSavings: number;
  monthlyTrends: MonthlyTrend[];
  topExpenseCategories: CategorySpend[];
  budgetAlerts: BudgetStatus[];
}
export interface MonthlyTrend { year: number; month: number; income: number; expenses: number; }
export interface CategorySpend { categoryName: string; color: string; amount: number; percentage: number; }

// ---- Forecast (rich diagnostic report) ----

export interface Forecast {
  forMonth: number;
  forYear: number;
  income: Projection;
  expenses: Projection;
  netSavings: Projection;
  categories: CategoryForecast[];
  backtest: BacktestPoint[];
  insights: ForecastInsight[];
  budgetRisks: BudgetRisk[];
  meta: ForecastMeta;
}

export interface Projection {
  predicted: number;
  confidenceLow: number;
  confidenceHigh: number;
  lastMonth: number;
  avgLast3Months: number;
  changePercent: number;
}

export interface CategoryForecast {
  categoryId: string;
  categoryName: string;
  color: string;
  predicted: number;
  confidenceLow: number;
  confidenceHigh: number;
  actualLastMonth: number;
  avgLast3Months: number;
  mape: number;
  trend: 'rising' | 'falling' | 'stable' | 'volatile';
  confidence: 'high' | 'medium' | 'low';
  history: HistoryPoint[];
}

export interface HistoryPoint { year: number; month: number; amount: number; }

export interface BacktestPoint {
  year: number;
  month: number;
  actualExpenses: number;
  predictedExpenses: number;
  actualIncome: number;
  predictedIncome: number;
}

export interface ForecastInsight {
  severity: 'info' | 'positive' | 'warning' | 'critical';
  icon: string;
  title: string;
  detail: string;
}

export interface BudgetRisk {
  budgetId: string;
  categoryName: string;
  color: string;
  budgetLimit: number;
  predictedSpend: number;
  predictedUsagePercent: number;
  likelyToOverrun: boolean;
}

export interface ForecastMeta {
  historyMonthsAvailable: number;
  overallAccuracy: number;
  modelVersion: string;
}
