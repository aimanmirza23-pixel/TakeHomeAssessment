import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnDestroy,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ClaimsApi, QueueFilters } from '../../core/api';
import { money, relativeDays, statusClass, statusLabel, typeLabel } from '../../core/format';
import { ClaimDetail, ClaimStatus, ClaimSummary, DecisionOutcome } from '../../core/models';
import { Session } from '../../core/session';
import { ClaimDetailCard } from '../../shared/claim-detail';

type Scope = 'mine' | 'unassigned' | 'all';
type Panel = 'info' | 'assess' | 'decide' | null;

@Component({
  selector: 'app-officer',
  imports: [FormsModule, ClaimDetailCard],
  templateUrl: './officer.html',
  styleUrl: './officer.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OfficerView implements OnDestroy {
  protected readonly session = inject(Session);
  private readonly api = inject(ClaimsApi);

  protected readonly queue = signal<ClaimSummary[]>([]);
  protected readonly detail = signal<ClaimDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly detailLoading = signal(false);
  protected readonly working = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly selectedId = signal<string | null>(null);
  protected readonly scope = signal<Scope>('unassigned');
  protected readonly selectedMarket = signal(this.session.currentOfficer().marketCode);
  protected readonly statusFilter = signal<ClaimStatus | ''>('');
  protected readonly panel = signal<Panel>(null);
  protected readonly live = signal(false);
  protected readonly portfolioLive = signal(false);

  protected readonly money = money;
  protected readonly statusClass = statusClass;
  protected readonly statusLabel = statusLabel;
  protected readonly typeLabel = typeLabel;
  protected readonly relativeDays = relativeDays;

  protected readonly statuses: ClaimStatus[] = [
    'Submitted',
    'UnderReview',
    'InformationRequested',
    'Assessed',
    'Settled',
    'Rejected',
  ];

  protected question = '';
  protected assessAmount: number | null = null;
  protected assessNotes = '';
  protected decisionOutcome: DecisionOutcome = 'Settled';
  protected decisionReason = '';

  protected readonly homeMarketCode = computed(() => this.session.currentOfficer().marketCode);
  protected readonly marketCode = computed(() => this.selectedMarket());
  protected readonly markets = [
    { code: 'SG', name: 'Singapore' },
    { code: 'MY', name: 'Malaysia' },
    { code: 'TH', name: 'Thailand' },
    { code: 'HK', name: 'Hong Kong' },
    { code: 'ID', name: 'Indonesia' },
    { code: 'VN', name: 'Vietnam' },
  ];

  protected readonly isMine = computed(
    () => this.detail()?.assignedOfficer?.id === this.session.officerId(),
  );

  protected readonly queueCount = computed(() => this.queue().length);

  protected readonly awaitingCount = computed(
    () => this.queue().filter((claim) => claim.status === 'InformationRequested').length,
  );

  protected readonly oldestDays = computed(() =>
    this.queue().reduce((oldest, claim) => Math.max(oldest, claim.ageDays), 0),
  );

  private lastKey: string | null = null;
  private liveSubscription?: Subscription;
  private portfolioSubscription?: Subscription;
  private watchedId: string | null = null;

  constructor() {
    this.portfolioSubscription = this.api.watchPortfolio().subscribe(() => {
      this.loadQueue(false, false);
    });
    this.portfolioLive.set(true);

    effect(() => {
      const key = [
        this.session.officerId(),
        this.marketCode(),
        this.scope(),
        this.statusFilter(),
      ].join('|');

      if (key === this.lastKey) {
        return;
      }

      const isInitialLoad = this.lastKey === null;
      const officerChanged =
        this.lastKey !== null && this.lastKey.split('|')[0] !== this.session.officerId();
      this.lastKey = key;

      if (officerChanged) {
        this.stopWatching();
        this.selectedId.set(null);
        this.detail.set(null);
        this.panel.set(null);
        this.notice.set(null);
        this.selectedMarket.set(this.homeMarketCode());
        this.scope.set('unassigned');
        return;
      }

      this.loadQueue(isInitialLoad);
    });
  }

  ngOnDestroy(): void {
    this.stopWatching();
    this.portfolioSubscription?.unsubscribe();
  }

  protected setScope(scope: Scope): void {
    if (scope === 'mine' && this.marketCode() !== this.homeMarketCode()) {
      return;
    }

    this.scope.set(scope);
    this.panel.set(null);
  }

  protected setMarket(marketCode: string): void {
    if (marketCode === this.marketCode()) {
      return;
    }

    this.selectedMarket.set(marketCode);
    this.stopWatching();
    this.selectedId.set(null);
    this.detail.set(null);
    this.panel.set(null);

    if (marketCode !== this.homeMarketCode()) {
      this.scope.set('all');
    }
  }

  protected setStatus(status: ClaimStatus | ''): void {
    this.statusFilter.set(status);
    this.panel.set(null);
  }

  protected select(claim: ClaimSummary): void {
    this.selectedId.set(claim.id);
    this.detail.set(null);
    this.panel.set(null);
    this.resetForms();
    this.watch(claim.id);
    this.loadDetail(claim.id);
  }

  protected refresh(): void {
    this.loadQueue(false);
    const selected = this.selectedId();
    if (selected) {
      this.loadDetail(selected);
    }
  }

  protected togglePanel(panel: Exclude<Panel, null>): void {
    this.panel.update((current) => (current === panel ? null : panel));
    this.error.set(null);
  }

  protected assignToMe(): void {
    const claim = this.detail();
    if (!claim) {
      return;
    }

    this.run(claim.id, this.api.assign(claim.id, this.session.officerId()), 'Claim assigned to you.');
  }

  protected requestInformation(): void {
    const claim = this.detail();
    const question = this.question.trim();
    if (!claim || !question) {
      return;
    }

    this.run(
      claim.id,
      this.api.requestInformation(claim.id, this.session.officerId(), question),
      'Information request sent to the claimant.',
      () => {
        this.question = '';
        this.panel.set(null);
      },
    );
  }

  protected submitAssessment(): void {
    const claim = this.detail();
    const amount = Number(this.assessAmount);
    if (!claim || !Number.isFinite(amount) || amount <= 0) {
      return;
    }

    this.run(
      claim.id,
      this.api.assess(claim.id, this.session.officerId(), amount, this.assessNotes.trim()),
      'Assessment saved.',
      () => {
        this.assessAmount = null;
        this.assessNotes = '';
        this.panel.set(null);
      },
    );
  }

  protected submitDecision(): void {
    const claim = this.detail();
    const reason = this.decisionReason.trim();
    if (!claim || !reason) {
      return;
    }

    this.run(
      claim.id,
      this.api.decide(claim.id, this.session.officerId(), this.decisionOutcome, reason),
      `Claim ${this.decisionOutcome.toLowerCase()}.`,
      () => {
        this.decisionReason = '';
        this.panel.set(null);
      },
    );
  }

  protected isClosed(status: ClaimStatus): boolean {
    return status === 'Settled' || status === 'Rejected';
  }

  private loadQueue(autoSelect: boolean, showSpinner = true): void {
    if (showSpinner) {
      this.loading.set(true);
    }
    this.error.set(null);

    const filters: QueueFilters = {
      marketCode: this.marketCode(),
      status: this.statusFilter() || undefined,
    };

    if (this.scope() === 'mine') {
      filters.assignedOfficerId = this.session.officerId();
    } else if (this.scope() === 'unassigned') {
      filters.unassigned = true;
    }

    this.api.getQueue(filters).subscribe({
      next: (queue) => {
        this.loading.set(false);
        this.queue.set(queue);

        if (queue.length === 0) {
          if (autoSelect) {
            this.stopWatching();
            this.selectedId.set(null);
            this.detail.set(null);
          }
          return;
        }

        const selected = this.selectedId();
        if (!selected) {
          const preferred =
            queue.find((claim) => claim.status !== 'Settled' && claim.status !== 'Rejected') ??
            queue[0];

          this.selectedId.set(preferred.id);
          this.watch(preferred.id);
          this.loadDetail(preferred.id);
        }
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.describeError(err));
      },
    });
  }

  private loadDetail(claimId: string): void {
    this.detailLoading.set(true);

    this.api.getClaim(claimId).subscribe({
      next: (claim) => {
        this.detailLoading.set(false);
        this.detail.set(claim);
      },
      error: (err) => {
        this.detailLoading.set(false);
        this.error.set(this.describeError(err));
      },
    });
  }

  private run(
    claimId: string,
    request: ReturnType<ClaimsApi['assign']>,
    message: string,
    after?: () => void,
  ): void {
    this.working.set(true);
    this.error.set(null);
    this.notice.set(null);

    request.subscribe({
      next: (updated) => {
        this.working.set(false);
        this.detail.set(updated);
        this.selectedId.set(updated.id);
        this.notice.set(message);
        this.watch(updated.id);
        after?.();

        if (this.scope() === 'unassigned') {
          // The claim now belongs to an officer, so it has left the unassigned queue.
          // Follow it into "my work" instead of leaving an empty list beside the detail.
          this.scope.set('mine');
        } else {
          this.loadQueue(false);
        }
      },
      error: (err) => {
        this.working.set(false);
        this.error.set(this.describeError(err));
      },
    });
  }

  private watch(claimId: string): void {
    if (this.watchedId === claimId) {
      return;
    }

    this.stopWatching();
    this.watchedId = claimId;

    this.liveSubscription = this.api.watchClaim(claimId).subscribe(() => {
      this.loadDetail(claimId);
      this.loadQueue(false, false);
    });

    this.live.set(true);
  }

  private stopWatching(): void {
    this.liveSubscription?.unsubscribe();
    this.liveSubscription = undefined;
    this.watchedId = null;
    this.live.set(false);
  }

  private resetForms(): void {
    this.question = '';
    this.assessAmount = null;
    this.assessNotes = '';
    this.decisionOutcome = 'Settled';
    this.decisionReason = '';
  }

  private describeError(err: unknown): string {
    const fallback = 'Something went wrong. Please try again.';
    if (typeof err !== 'object' || err === null) {
      return fallback;
    }

    const problem = err as { error?: { detail?: string; title?: string } };
    return problem.error?.detail ?? problem.error?.title ?? fallback;
  }
}
