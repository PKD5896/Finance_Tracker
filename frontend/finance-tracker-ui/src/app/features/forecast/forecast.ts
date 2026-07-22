import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BaseChartDirective } from 'ng2-charts';
import { ChartConfiguration } from 'chart.js';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ApiService } from '../../core/services/api.service';
import { Forecast, CategoryForecast } from '../../models/dashboard.model';
import { MoneyPipe } from '../../shared/pipes/money.pipe';

@Component({
  selector: 'app-forecast',
  standalone: true,
  imports: [
    CommonModule, RouterLink, BaseChartDirective,
    MatIconModule, MatButtonModule, MatProgressSpinnerModule, MatTooltipModule,
    MoneyPipe
  ],
  templateUrl: './forecast.html'
})
export class ForecastComponent implements OnInit {
  forecast = signal<Forecast | null>(null);
  loading = signal(true);
  expandedCategoryId = signal<string | null>(null);

  monthNames = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];

  // --- Backtest chart (predicted vs actual expenses + income) ---
  backtestChartData = computed<ChartConfiguration<'line'>['data']>(() => {
    const f = this.forecast();
    if (!f) return { labels: [], datasets: [] };
    const labels = f.backtest.map(p => `${this.monthNames[p.month - 1]} ${p.year}`);
    return {
      labels,
      datasets: [
        { label: 'Actual expenses',    data: f.backtest.map(p => p.actualExpenses),    borderColor: '#c0353c', backgroundColor: 'rgba(192,53,60,.10)', borderWidth: 2.5, tension: 0.35, fill: false, pointRadius: 4 },
        { label: 'Predicted expenses', data: f.backtest.map(p => p.predictedExpenses), borderColor: '#c0353c', borderDash: [5, 4], borderWidth: 2, tension: 0.35, fill: false, pointRadius: 3, pointStyle: 'rectRot' },
        { label: 'Actual income',      data: f.backtest.map(p => p.actualIncome),      borderColor: '#0a7d5f', backgroundColor: 'rgba(10,125,95,.10)', borderWidth: 2.5, tension: 0.35, fill: false, pointRadius: 4 },
        { label: 'Predicted income',   data: f.backtest.map(p => p.predictedIncome),   borderColor: '#0a7d5f', borderDash: [5, 4], borderWidth: 2, tension: 0.35, fill: false, pointRadius: 3, pointStyle: 'rectRot' }
      ]
    };
  });

  backtestChartOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 14, font: { size: 11 } } } },
    scales: {
      x: { grid: { display: false } },
      y: { grid: { color: 'rgba(148,163,184,.15)' }, ticks: { callback: v => '₹' + v } }
    }
  };

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getForecast().subscribe({
      next: f => { this.forecast.set(f); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
  }

  monthLabel(month: number, year: number) {
    return `${this.monthNames[month - 1]} ${year}`;
  }

  toggleCategory(id: string) {
    this.expandedCategoryId.update(curr => curr === id ? null : id);
  }

  sparklineData(category: CategoryForecast): ChartConfiguration<'line'>['data'] {
    const labels = category.history.map(h => `${this.monthNames[h.month - 1]} ${h.year}`);
    return {
      labels,
      datasets: [{
        data: category.history.map(h => h.amount),
        borderColor: category.color,
        backgroundColor: this.hexToRgba(category.color, 0.12),
        borderWidth: 2,
        tension: 0.35,
        fill: true,
        pointRadius: 2,
        pointBackgroundColor: category.color
      }]
    };
  }

  sparklineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false }, tooltip: { enabled: true } },
    scales: {
      x: { display: false },
      y: { display: false, beginAtZero: true }
    }
  };

  private hexToRgba(hex: string, alpha: number): string {
    const h = hex.replace('#', '');
    const r = parseInt(h.length === 3 ? h[0] + h[0] : h.substring(0, 2), 16);
    const g = parseInt(h.length === 3 ? h[1] + h[1] : h.substring(2, 4), 16);
    const b = parseInt(h.length === 3 ? h[2] + h[2] : h.substring(4, 6), 16);
    return `rgba(${r},${g},${b},${alpha})`;
  }

  trendIcon(trend: string): string {
    switch (trend) {
      case 'rising':   return 'trending_up';
      case 'falling':  return 'trending_down';
      case 'volatile': return 'shuffle';
      default:         return 'trending_flat';
    }
  }
}
