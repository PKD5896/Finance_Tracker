import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BaseChartDirective } from 'ng2-charts';
import { ChartConfiguration, ChartData } from 'chart.js';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiService } from '../../core/services/api.service';
import { DashboardSummary } from '../../models/dashboard.model';
import { MoneyPipe } from '../../shared/pipes/money.pipe';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, BaseChartDirective, RouterLink, MatIconModule, MatButtonModule, MatProgressSpinnerModule, MoneyPipe],
  templateUrl: './dashboard.html'
})
export class DashboardComponent implements OnInit {
  summary: DashboardSummary | null = null;
  loading = true;

  get isEmpty(): boolean {
    return !!this.summary &&
      this.summary.totalIncome === 0 &&
      this.summary.totalExpenses === 0 &&
      this.summary.monthlyTrends.length === 0 &&
      this.summary.topExpenseCategories.length === 0;
  }

  lineChartData: ChartConfiguration<'line'>['data'] = { labels: [], datasets: [] };
  lineChartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 12 } } } },
    scales: {
      x: { grid: { display: false } },
      y: { grid: { color: '#f1f5f9' }, ticks: { callback: v => '₹' + v } }
    }
  };

  pieChartData: ChartData<'doughnut'> = { labels: [], datasets: [] };
  pieChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '60%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 12 } } } }
  };

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getDashboard().subscribe({
      next: s => { this.summary = s; this.buildCharts(s); this.loading = false; },
      error: () => this.loading = false
    });
  }

  private buildCharts(s: DashboardSummary) {
    this.lineChartData = {
      labels: s.monthlyTrends.map(t => `${t.year}-${String(t.month).padStart(2, '0')}`),
      datasets: [
        { label: 'Income',   data: s.monthlyTrends.map(t => t.income),   borderColor: '#0a7d5f', backgroundColor: 'rgba(10,125,95,.10)', tension: 0.35, fill: true, borderWidth: 2.5, pointRadius: 3, pointBackgroundColor: '#0a7d5f' },
        { label: 'Expenses', data: s.monthlyTrends.map(t => t.expenses), borderColor: '#c0353c', backgroundColor: 'rgba(192,53,60,.10)', tension: 0.35, fill: true, borderWidth: 2.5, pointRadius: 3, pointBackgroundColor: '#c0353c' }
      ]
    };
    this.pieChartData = {
      labels: s.topExpenseCategories.map(c => c.categoryName),
      datasets: [{
        data: s.topExpenseCategories.map(c => c.amount),
        backgroundColor: s.topExpenseCategories.map(c => c.color),
        borderWidth: 0
      }]
    };
  }
}
