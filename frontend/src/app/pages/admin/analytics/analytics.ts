import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { DashboardService } from '../../../core/dashboard.service';
import { Analytics } from '../../../core/models';

@Component({
  selector: 'app-analytics',
  imports: [DatePipe, RouterLink],
  templateUrl: './analytics.html',
  styleUrl: './analytics.css'
})
export class AnalyticsPage implements OnInit {
  analytics = signal<Analytics | null>(null);
  loading = signal(true);
  error = signal('');

  constructor(private dashboardService: DashboardService) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');

    this.dashboardService.getAnalytics().subscribe({
      next: (analytics) => {
        this.analytics.set(analytics);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load analytics. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  // Width in percent for a horizontal bar
  barWidth(count: number, max: number): number {
    if (max <= 0) {
      return 0;
    }

    return Math.round((count * 100) / max);
  }

  // Height in percent for a vertical weekly bar
  barHeight(count: number, max: number): number {
    if (max <= 0) {
      return 0;
    }

    return count === 0 ? 2 : Math.max(6, Math.round((count * 100) / max));
  }

  maxFunnel(): number {
    const stages = this.analytics()?.funnel ?? [];
    return Math.max(1, ...stages.map((stage) => stage.count));
  }

  maxBranch(): number {
    const branches = this.analytics()?.offersByBranch ?? [];
    return Math.max(1, ...branches.map((branch) => branch.count));
  }

  maxCompany(): number {
    const companies = this.analytics()?.offersByCompany ?? [];
    return Math.max(1, ...companies.map((company) => company.count));
  }

  maxWeek(): number {
    const weeks = this.analytics()?.applicationsPerWeek ?? [];
    return Math.max(1, ...weeks.map((week) => week.count));
  }
}
