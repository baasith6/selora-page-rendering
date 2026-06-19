import { Component, inject, OnInit, signal } from '@angular/core';
import { Card } from 'primeng/card';
import { ApiService, DashboardStats } from '../../core/services/api.service';

@Component({
  selector: 'app-dashboard',
  imports: [Card],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private readonly api = inject(ApiService);

  readonly stats = signal<DashboardStats | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.api.getDashboardStats().subscribe({
      next: (stats) => {
        this.stats.set(stats);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load dashboard stats.');
        this.loading.set(false);
      },
    });
  }
}
