import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { forkJoin, Subscription } from 'rxjs';
import { ClaimsApi } from '../../core/api';
import { dateTime, money, number, statusClass, statusLabel } from '../../core/format';
import { ManagerSummary, WorkloadSummary } from '../../core/models';

@Component({
  selector: 'app-manager',
  imports: [],
  templateUrl: './manager.html',
  styleUrl: './manager.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagerView implements OnInit, OnDestroy {
  private readonly api = inject(ClaimsApi);

  protected readonly summary = signal<ManagerSummary | null>(null);
  protected readonly workload = signal<WorkloadSummary | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly asOf = signal<string | null>(null);
  protected readonly live = signal(false);

  private portfolioSubscription?: Subscription;
  protected readonly money = money;
  protected readonly number = number;
  protected readonly dateTime = dateTime;
  protected readonly statusClass = statusClass;
  protected readonly statusLabel = statusLabel;

  protected readonly totalStatusCount = computed(
    () => this.summary()?.statusCounts.reduce((sum, row) => sum + row.count, 0) ?? 0,
  );

  protected readonly maxOfficerOpen = computed(() =>
    Math.max(1, ...(this.workload()?.officers.map((officer) => officer.assignedOpen) ?? [1])),
  );

  protected readonly currencyTotals = computed(() => {
    const totals = new Map<string, { exposure: number; reserve: number; claims: number }>();

    for (const row of this.summary()?.exposureByMarket ?? []) {
      const current = totals.get(row.currency) ?? { exposure: 0, reserve: 0, claims: 0 };
      totals.set(row.currency, {
        exposure: current.exposure + row.estimatedExposure,
        reserve: current.reserve + row.reserveAmount,
        claims: current.claims + row.openClaims,
      });
    }

    return [...totals.entries()].map(([currency, value]) => ({ currency, ...value }));
  });

  ngOnInit(): void {
    this.portfolioSubscription = this.api.watchPortfolio().subscribe(() => this.load(false));
    this.live.set(true);
    this.load();
  }

  ngOnDestroy(): void {
    this.portfolioSubscription?.unsubscribe();
  }

  protected load(showSpinner = true): void {
    if (showSpinner) {
      this.loading.set(true);
    }
    this.error.set(null);

    forkJoin({
      summary: this.api.getManagerSummary(),
      workload: this.api.getWorkload(),
    }).subscribe({
      next: ({ summary, workload }) => {
        this.loading.set(false);
        this.summary.set(summary);
        this.workload.set(workload);
        this.asOf.set(new Date().toISOString());
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.describeError(err));
      },
    });
  }

  protected share(count: number): number {
    const total = this.totalStatusCount();
    return total === 0 ? 0 : Math.round((count / total) * 100);
  }

  protected barWidth(open: number): number {
    return Math.round((open / this.maxOfficerOpen()) * 100);
  }

  private describeError(err: unknown): string {
    const fallback = 'Could not load the portfolio summary. Please retry.';
    if (typeof err !== 'object' || err === null) {
      return fallback;
    }

    const problem = err as { error?: { detail?: string; title?: string } };
    return problem.error?.detail ?? problem.error?.title ?? fallback;
  }
}
