import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  OnDestroy,
  signal,
} from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ClaimsApi } from '../../core/api';
import { money, openInformationRequests, relativeDays, statusClass, statusLabel, typeLabel } from '../../core/format';
import { ClaimDetail, ClaimSummary, ClaimType } from '../../core/models';
import { Session } from '../../core/session';
import { ClaimDetailCard } from '../../shared/claim-detail';

@Component({
  selector: 'app-claimant',
  imports: [FormsModule, ClaimDetailCard],
  templateUrl: './claimant.html',
  styleUrl: './claimant.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ClaimantView implements OnDestroy {
  protected readonly session = inject(Session);
  private readonly api = inject(ClaimsApi);

  protected readonly claims = signal<ClaimSummary[]>([]);
  protected readonly detail = signal<ClaimDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly detailLoading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly showForm = signal(false);
  protected readonly submitting = signal(false);
  protected readonly responding = signal(false);
  protected readonly selectedId = signal<string | null>(null);
  protected readonly responseText = signal('');
  protected readonly draftEvidence = signal<File[]>([]);
  protected readonly responseEvidence = signal<File[]>([]);
  protected readonly live = signal(false);

  protected readonly money = money;
  protected readonly statusClass = statusClass;
  protected readonly statusLabel = statusLabel;
  protected readonly typeLabel = typeLabel;
  protected readonly relativeDays = relativeDays;

  protected draft = this.emptyDraft();

  protected readonly firstName = computed(
    () => this.session.currentClaimant().name.split(' ')[0],
  );

  protected readonly openCount = computed(
    () => this.claims().filter((claim) => !this.isClosed(claim.status)).length,
  );

  protected readonly awaitingReply = computed(
    () => this.claims().filter((claim) => claim.status === 'InformationRequested').length,
  );

  protected readonly settledCount = computed(
    () => this.claims().filter((claim) => claim.status === 'Settled').length,
  );

  protected readonly openRequests = computed(
    () => this.detail()?.informationRequests.filter((request) => request.isOpen) ?? [],
  );
  protected readonly remainingEvidence = computed(
    () => Math.max(0, 5 - (this.detail()?.evidence.length ?? 0)),
  );

  private lastLoadedClaimant: string | null = null;
  private liveSubscription?: Subscription;
  private watchedId: string | null = null;

  constructor() {
    effect(() => {
      const claimantId = this.session.claimantId();
      if (claimantId === this.lastLoadedClaimant) {
        return;
      }

      this.lastLoadedClaimant = claimantId;
      this.stopWatching();
      this.selectedId.set(null);
      this.detail.set(null);
      this.responseEvidence.set([]);
      this.notice.set(null);
      this.loadClaims(claimantId, true);
    });
  }

  ngOnDestroy(): void {
    this.stopWatching();
  }

  protected toggleForm(): void {
    this.showForm.update((open) => !open);
    if (this.showForm()) {
      this.draft = this.emptyDraft(this.session.currentClaimant().marketCode);
      this.draftEvidence.set([]);
    }
    this.error.set(null);
    this.notice.set(null);
  }

  protected select(claim: ClaimSummary): void {
    this.selectedId.set(claim.id);
    this.detail.set(null);
    this.responseEvidence.set([]);
    if (this.responseEvidenceInput) {
      this.responseEvidenceInput.value = '';
    }
    this.watch(claim.id);
    this.loadDetail(claim.id);
  }

  protected submitClaim(form: NgForm): void {
    if (form.invalid || !this.draft.description.trim()) {
      return;
    }

    this.submitting.set(true);
    this.error.set(null);
    this.notice.set(null);

    const claimant = this.session.currentClaimant();

    this.api
      .submitClaimWithEvidence({
        claimantId: claimant.id,
        marketCode: this.draft.marketCode,
        type: this.draft.type,
        incidentDate: this.draft.incidentDate,
        description: this.draft.description.trim(),
        estimatedLiability: Number(this.draft.estimatedLiability),
      }, this.draftEvidence())
      .subscribe({
        next: (created) => {
          this.submitting.set(false);
          this.showForm.set(false);
          this.draft = this.emptyDraft();
          this.draftEvidence.set([]);
          this.notice.set(`Claim ${created.referenceNumber} submitted. We will keep you posted.`);
          this.selectedId.set(created.id);
          this.detail.set(created);
          this.watch(created.id);
          this.loadClaims(claimant.id, false);
        },
        error: (err) => {
          this.submitting.set(false);
          this.error.set(this.describeError(err));
        },
      });
  }

  protected respond(requestId: string): void {
    const text = this.responseText().trim();
    if (!text) {
      return;
    }

    const claim = this.detail();
    if (!claim) {
      return;
    }

    this.responding.set(true);
    this.error.set(null);

    this.api
      .provideInformationWithEvidence(claim.id, {
        claimantId: this.session.claimantId(),
        informationRequestId: requestId,
        response: text,
      }, this.responseEvidence())
      .subscribe({
        next: (updated) => {
          this.responding.set(false);
          this.responseText.set('');
          this.responseEvidence.set([]);
          if (this.responseEvidenceInput) {
            this.responseEvidenceInput.value = '';
          }
          this.detail.set(updated);
          this.notice.set('Thanks â€” your response is with the claims officer.');
          this.loadClaims(this.session.claimantId(), false);
        },
        error: (err) => {
          this.responding.set(false);
          this.error.set(this.describeError(err));
        },
      });
  }

  protected isClosed(status: ClaimSummary['status']): boolean {
    return status === 'Settled' || status === 'Rejected';
  }

  protected setDraftEvidence(event: Event): void {
    const files = this.readEvidenceFiles(event, 0);
    if (files) {
      this.draftEvidence.set(files);
    } else {
      this.draftEvidence.set([]);
    }
  }

  protected setResponseEvidence(event: Event): void {
    const files = this.readEvidenceFiles(event, this.detail()?.evidence.length ?? 0);
    if (files) {
      this.responseEvidence.set(files);
    } else {
      this.responseEvidence.set([]);
    }
  }

  protected evidenceSize(bytes: number): string {
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }

  protected trackById(_: number, claim: ClaimSummary): string {
    return claim.id;
  }

  protected refreshed(): void {
    this.loadClaims(this.session.claimantId(), false);
    const selected = this.selectedId();
    if (selected) {
      this.loadDetail(selected);
    }
  }

  private loadClaims(claimantId: string, autoSelect: boolean, showSpinner = true): void {
    if (showSpinner) {
      this.loading.set(true);
    }
    this.error.set(null);

    this.api.getClaimantClaims(claimantId).subscribe({
      next: (claims) => {
        this.loading.set(false);
        this.claims.set(claims);

        const selected = this.selectedId();
        const selectionExists = selected && claims.some((claim) => claim.id === selected);

        if ((autoSelect || !selectionExists) && claims.length > 0) {
          this.selectedId.set(claims[0].id);
          this.watch(claims[0].id);
          this.loadDetail(claims[0].id);
        } else if (claims.length === 0) {
          this.stopWatching();
          this.selectedId.set(null);
          this.detail.set(null);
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

  private watch(claimId: string): void {
    if (this.watchedId === claimId) {
      return;
    }

    this.stopWatching();
    this.watchedId = claimId;

    this.liveSubscription = this.api.watchClaim(claimId).subscribe(() => {
      this.loadDetail(claimId);
      this.loadClaims(this.session.claimantId(), false, false);
    });

    this.live.set(true);
  }

  private stopWatching(): void {
    this.liveSubscription?.unsubscribe();
    this.liveSubscription = undefined;
    this.watchedId = null;
    this.live.set(false);
  }

  private emptyDraft(marketCode = this.session.currentClaimant().marketCode) {
    const today = new Date();
    const iso = new Date(today.getTime() - today.getTimezoneOffset() * 60_000)
      .toISOString()
      .slice(0, 10);

    return {
      type: 'Motor' as ClaimType,
      marketCode,
      incidentDate: iso,
      description: '',
      estimatedLiability: 1500,
    };
  }

  private responseEvidenceInput: HTMLInputElement | null = null;

  private readEvidenceFiles(event: Event, existingCount: number): File[] | null {
    if (!(event.target instanceof HTMLInputElement)) {
      return null;
    }

    const input = event.target;
    if (input.id.startsWith('response-evidence')) {
      this.responseEvidenceInput = input;
    }

    const files = Array.from(input.files ?? []);
    const maximumBytes = 25 * 1024 * 1024;
    if (existingCount + files.length > 5) {
      this.error.set('A claim can have up to 5 evidence files in total.');
      input.value = '';
      return null;
    }

    if (files.some((file) => file.size === 0 || file.size > maximumBytes)) {
      this.error.set('Each evidence file must be larger than 0 bytes and no more than 25 MB.');
      input.value = '';
      return null;
    }

    this.error.set(null);
    return files;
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
