import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: 'auth/login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login/login').then(m => m.LoginComponent)
  },
  {
    path: 'auth/register',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register/register').then(m => m.RegisterComponent)
  },
  {
    path: '',
    canActivate: [authGuard],
    children: [
      { path: 'dashboard',         loadComponent: () => import('./features/dashboard/dashboard').then(m => m.DashboardComponent) },
      { path: 'transactions',      loadComponent: () => import('./features/transactions/transaction-list/transaction-list').then(m => m.TransactionListComponent) },
      { path: 'transactions/new',  loadComponent: () => import('./features/transactions/transaction-form/transaction-form').then(m => m.TransactionFormComponent) },
      { path: 'budgets',           loadComponent: () => import('./features/budgets/budgets').then(m => m.BudgetsComponent) },
      { path: 'forecast',          loadComponent: () => import('./features/forecast/forecast').then(m => m.ForecastComponent) },
      { path: 'settings',          loadComponent: () => import('./features/settings/settings').then(m => m.SettingsComponent) },
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
