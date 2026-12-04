import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ClaimsApiService } from '../../api/claims-api.service';
import { getApiErrorMessage } from '../../api/api-error';
import {
  AssessClaimRequest,
  ClaimDetailsDto,
  ClaimStatus,
  ClaimSummaryDto,
  DecideClaimRequest,
  DecisionOutcome,
  OfficerWorkloadQuery,
  PagedResult,
  RequestInformationRequest,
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
  imports: [DatePipe, DecimalPipe],
  selector: 'app-officer',
  styleUrl: './officer.component.scss',
  templateUrl: './officer.component.html',
})
export class OfficerComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly roleContext = inject(RoleContextService);

  readonly markets = MARKET_CODES;
  readonly statuses = CLAIM_STATUSES;
  readonly selectedMarket = signal<MarketCode>('TH');
  readonly statusFilter = signal<ClaimStatus | ''>('');
  readonly assignedOfficerFilter = signal('');
  readonly pageNumber = signal(1);
  readonly pageSize = 10;
  readonly worklist = signal<PagedResult<ClaimSummaryDto> | null>(null);
  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil((this.worklist()?.totalCount ?? 0) / this.pageSize)),
  );
  readonly workloadSummary = signal<WorkloadSummaryDto[]>([]);
  readonly myAssignedCount = signal<number | null>(null);
  readonly totalTeamClaims = computed(() =>
    this.workloadSummary().reduce((total, entry) => total + entry.claimCount, 0),
  );
  readonly settledClaims = computed(() => this.summaryCount('Settled'));
  readonly rejectedClaims = computed(() => this.summaryCount('Rejected'));
  readonly decidedClaims = computed(() => this.settledClaims() + this.rejectedClaims());
  readonly openTeamClaims = computed(() => this.totalTeamClaims() - this.decidedClaims());
  readonly settlementRate = computed(() => {
    const decided = this.decidedClaims();
    return decided === 0 ? 0 : Math.round((this.settledClaims() / decided) * 100);
  });
  readonly selectedClaim = signal<ClaimDetailsDto | null>(null);
  readonly requestQuestion = signal('');
  readonly assessmentNotes = signal('');
  readonly recommendedAmount = signal(0);
  readonly decisionOutcome = signal<DecisionOutcome>('Settled');
  readonly decisionAmount = signal(0);
  readonly decisionReason = signal('');
  readonly isLoading = signal(false);
  readonly isLoadingSummary = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');

  ngOnInit(): void {
    this.roleContext.setRole('ClaimsOfficer');
    const context = this.roleContext.context();
    const market = MARKET_CODES.find((code) => context.marketCodes.includes(code)) ?? 'TH';
    this.selectedMarket.set(market);
    this.roleContext.setMarketCodes([market]);
    if (!context.userId.trim()) {
      this.roleContext.setUserId(`officer-${market.toLowerCase()}-demo`);
    }

    this.loadWorklist();
    this.loadSummary();
  }

  get officerId(): string {
    return this.roleContext.context().userId.trim();
  }

  summaryCount(status: ClaimStatus): number {
    return this.workloadSummary()
      .filter((entry) => entry.status === status)
      .reduce((count, entry) => count + entry.claimCount, 0);
  }

  setMarket(event: Event): void {
    const market = MARKET_CODES.find(
      (code) => code === (event.target as HTMLSelectElement).value,
    );
    if (!market) {
      this.errorMessage.set('Choose a supported market.');
      return;
    }

    this.selectedMarket.set(market);
    this.roleContext.setMarketCodes([market]);
    this.pageNumber.set(1);
    this.selectedClaim.set(null);
    this.loadWorklist();
    this.loadSummary();
  }

  setStatusFilter(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.statusFilter.set(CLAIM_STATUSES.find((status) => status === value) ?? '');
  }

  setAssignedOfficerFilter(event: Event): void {
    this.assignedOfficerFilter.set((event.target as HTMLInputElement).value);
  }

  setRequestQuestion(event: Event): void {
    this.requestQuestion.set((event.target as HTMLTextAreaElement).value);
  }

  setAssessmentNotes(event: Event): void {
    this.assessmentNotes.set((event.target as HTMLTextAreaElement).value);
  }

  setRecommendedAmount(event: Event): void {
    this.recommendedAmount.set(Number((event.target as HTMLInputElement).value));
  }

  setDecisionAmount(event: Event): void {
    this.decisionAmount.set(Number((event.target as HTMLInputElement).value));
  }

  setDecisionReason(event: Event): void {
    this.decisionReason.set((event.target as HTMLTextAreaElement).value);
  }

  applyFilters(): void {
    this.pageNumber.set(1);
    this.loadWorklist();
  }

  useMyQueue(): void {
    this.assignedOfficerFilter.set(this.officerId);
    this.pageNumber.set(1);
    this.loadWorklist();
  }

  clearOfficerFilter(): void {
    this.assignedOfficerFilter.set('');
    this.pageNumber.set(1);
    this.loadWorklist();
  }

  goToPage(page: number): void {
    const result = this.worklist();
    if (!result || page < 1 || page > this.totalPages()) {
      return;
    }

    this.pageNumber.set(page);
    this.loadWorklist();
  }

  selectClaim(claimId: string): void {
    this.errorMessage.set('');
    this.api.getClaim(claimId, this.selectedMarket()).subscribe({
      next: (claim) => this.selectedClaim.set(claim),
      error: (error: unknown) => this.showError(error),
    });
  }

  canActOnClaim(claim: ClaimDetailsDto): boolean {
    return this.officerId.length > 0 && claim.assignedOfficerId === this.officerId;
  }

  hasOutstandingInformation(claim: ClaimDetailsDto): boolean {
    return claim.informationRequests.some((request) => !request.response);
  }

  assignClaim(): void {
    const claim = this.selectedClaim();
    if (!claim) {
      return;
    }

    this.runAction(
      this.api.assignClaim(claim.claimId, this.selectedMarket()),
      `Claim ${claim.referenceNumber} assigned to ${this.officerId}.`,
    );
  }

  requestInformation(): void {
    const claim = this.selectedClaim();
    const question = this.requestQuestion().trim();
    if (!claim || !question) {
      this.errorMessage.set('Enter the information needed before sending the request.');
      return;
    }

    const request: RequestInformationRequest = { question };
    this.runAction(
      this.api.requestInformation(claim.claimId, this.selectedMarket(), request),
      'Information request sent to the claimant.',
      () => this.requestQuestion.set(''),
    );
  }

  assessClaim(): void {
    const claim = this.selectedClaim();
    const notes = this.assessmentNotes().trim();
    if (!claim || !notes) {
      this.errorMessage.set('Enter assessment notes before saving.');
      return;
    }

    const request: AssessClaimRequest = {
      notes,
      recommendedAmount: Number(this.recommendedAmount()),
    };
    this.runAction(
      this.api.assessClaim(claim.claimId, this.selectedMarket(), request),
      'Assessment recorded.',
      () => this.assessmentNotes.set(''),
    );
  }

  setDecisionOutcome(event: Event): void {
    const outcome = (event.target as HTMLSelectElement).value;
    if (outcome === 'Settled' || outcome === 'Rejected') {
      this.decisionOutcome.set(outcome);
      if (outcome === 'Rejected') {
        this.decisionAmount.set(0);
      }
    }
  }

  decideClaim(): void {
    const claim = this.selectedClaim();
    const reason = this.decisionReason().trim();
    if (!claim || !reason) {
      this.errorMessage.set('Enter the decision reason before saving.');
      return;
    }
    if (this.decisionOutcome() === 'Rejected' && Number(this.decisionAmount()) !== 0) {
      this.errorMessage.set('A rejected claim must have a decision amount of zero.');
      return;
    }

    const request: DecideClaimRequest = {
      outcome: this.decisionOutcome(),
      amount: Number(this.decisionAmount()),
      reason,
    };
    this.runAction(
      this.api.decideClaim(claim.claimId, this.selectedMarket(), request),
      `Claim ${claim.referenceNumber} decision saved.`,
      () => this.decisionReason.set(''),
    );
  }

  private loadWorklist(): void {
    const query: OfficerWorkloadQuery = {
      marketCode: this.selectedMarket(),
      page: this.pageNumber(),
      pageSize: this.pageSize,
    };
    const status = this.statusFilter();
    if (status) {
      query.status = status;
    }
    const assignedOfficerId = this.assignedOfficerFilter().trim();
    if (assignedOfficerId) {
      query.assignedOfficerId = assignedOfficerId;
    }

    this.isLoading.set(true);
    this.errorMessage.set('');
    this.api.getWorkload(query).subscribe({
      next: (result) => {
        this.worklist.set(result);
        this.isLoading.set(false);
      },
      error: (error: unknown) => {
        this.isLoading.set(false);
        this.showError(error);
      },
    });
  }

  private loadSummary(): void {
    this.isLoadingSummary.set(true);
    this.api.getWorkloadSummary([this.selectedMarket()]).subscribe({
      next: (summary) => {
        this.workloadSummary.set(summary);
        this.isLoadingSummary.set(false);
        this.loadMyAssignedCount();
      },
      error: (error: unknown) => {
        this.isLoadingSummary.set(false);
        this.myAssignedCount.set(null);
        this.showError(error);
      },
    });
  }

  private loadMyAssignedCount(): void {
    if (!this.officerId) {
      this.myAssignedCount.set(null);
      return;
    }

    this.api
      .getWorkload({
        marketCode: this.selectedMarket(),
        page: 1,
        pageSize: 1,
        assignedOfficerId: this.officerId,
      })
      .subscribe({
        next: (result) => this.myAssignedCount.set(result.totalCount),
        error: () => this.myAssignedCount.set(null),
      });
  }

  private runAction(
    action: ReturnType<ClaimsApiService['assignClaim']>,
    message: string,
    afterSuccess?: () => void,
  ): void {
    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    action.subscribe({
      next: (claim) => {
        this.selectedClaim.set(claim);
        this.isSaving.set(false);
        this.successMessage.set(message);
        afterSuccess?.();
        this.loadWorklist();
        this.loadSummary();
      },
      error: (error: unknown) => {
        this.isSaving.set(false);
        this.showError(error);
      },
    });
  }

  private showError(error: unknown): void {
    this.errorMessage.set(getApiErrorMessage(error));
  }
}
