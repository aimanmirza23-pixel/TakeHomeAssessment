import { DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ClaimsApiService } from '../../api/claims-api.service';
import { getApiErrorMessage } from '../../api/api-error';
import {
  ClaimStatus,
  LiabilityExposureDto,
  WorkloadSummaryDto,
} from '../../api/claims-api.models';
import { MARKET_CODES, MarketCode, RoleContextService } from '../../core/role-context.service';

const CLAIM_STATUSES: ClaimStatus[] = [
  'Submitted',
  'UnderReview',
  'InformationRequested',
  'Assessed',
  'Settled',
  'Rejected',
];

@Component({
  imports: [DecimalPipe],
  selector: 'app-manager',
  styleUrl: './manager.component.scss',
  templateUrl: './manager.component.html',
})
export class ManagerComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly roleContext = inject(RoleContextService);

  readonly markets = MARKET_CODES;
  readonly statuses = CLAIM_STATUSES;
  readonly selectedMarkets = signal<MarketCode[]>([]);
  readonly liabilityExposure = signal<LiabilityExposureDto[]>([]);
  readonly workloadSummary = signal<WorkloadSummaryDto[]>([]);
  readonly isLoadingExposure = signal(false);
  readonly isLoadingSummary = signal(false);
  readonly errorMessage = signal('');

  ngOnInit(): void {
    this.roleContext.setRole('Manager');
    if (!this.roleContext.context().userId.trim()) {
      this.roleContext.setUserId('regional-manager-demo');
    }

    this.selectedMarkets.set([...MARKET_CODES]);
    this.roleContext.setMarketCodes([...MARKET_CODES]);
    this.loadDashboard();
  }

  get totalClaims(): number {
    return this.workloadSummary().reduce((total, entry) => total + entry.claimCount, 0);
  }

  get openClaims(): number {
    return this.workloadSummary()
      .filter((entry) => entry.status !== 'Settled' && entry.status !== 'Rejected')
      .reduce((total, entry) => total + entry.claimCount, 0);
  }

  countForMarketAndStatus(marketCode: string, status: ClaimStatus): number {
    return this.workloadSummary()
      .filter((entry) => entry.marketCode === marketCode && entry.status === status)
      .reduce((total, entry) => total + entry.claimCount, 0);
  }

  toggleMarket(marketCode: MarketCode, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    const currentMarkets = this.selectedMarkets();
    const nextMarkets = checked
      ? [...currentMarkets, marketCode]
      : currentMarkets.filter((code) => code !== marketCode);

    if (nextMarkets.length === 0) {
      this.errorMessage.set('Select at least one market to load the regional summary.');
      return;
    }

    this.selectedMarkets.set([...new Set(nextMarkets)]);
    this.roleContext.setMarketCodes(this.selectedMarkets());
    this.errorMessage.set('');
    this.loadDashboard();
  }

  private loadDashboard(): void {
    const marketCodes = this.selectedMarkets();
    this.isLoadingExposure.set(true);
    this.isLoadingSummary.set(true);
    this.errorMessage.set('');

    this.api.getLiabilityExposure(marketCodes).subscribe({
      next: (exposure) => {
        this.liabilityExposure.set(exposure);
        this.isLoadingExposure.set(false);
      },
      error: (error: unknown) => {
        this.isLoadingExposure.set(false);
        this.showError(error);
      },
    });

    this.api.getWorkloadSummary(marketCodes).subscribe({
      next: (summary) => {
        this.workloadSummary.set(summary);
        this.isLoadingSummary.set(false);
      },
      error: (error: unknown) => {
        this.isLoadingSummary.set(false);
        this.showError(error);
      },
    });
  }

  private showError(error: unknown): void {
    this.errorMessage.set(getApiErrorMessage(error));
  }
}
