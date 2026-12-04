import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule, NgForm } from '@angular/forms';
import { ClaimsApiService } from '../../api/claims-api.service';
import {
  ClaimDetailsDto,
  ClaimType,
  ClaimSummaryDto,
  DemoClaimantProfileDto,
  SubmitClaimRequest,
} from '../../api/claims-api.models';
import { MARKET_CODES, RoleContextService } from '../../core/role-context.service';

@Component({
  imports: [DatePipe, DecimalPipe, FormsModule],
  selector: 'app-claimant',
  styleUrl: './claimant.component.scss',
  templateUrl: './claimant.component.html',
})
export class ClaimantComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  private readonly roleContext = inject(RoleContextService);

  readonly profiles = signal<DemoClaimantProfileDto[]>([]);
  readonly selectedProfileId = signal('');
  readonly claims = signal<ClaimSummaryDto[]>([]);
  readonly selectedClaim = signal<ClaimDetailsDto | null>(null);
  readonly responseDrafts = signal<Record<string, string>>({});
  readonly activeProfile = computed(() =>
    this.profiles().find((profile) => profile.claimantId === this.selectedProfileId()),
  );
  readonly isLoadingProfiles = signal(false);
  readonly isLoadingClaims = signal(false);
  readonly isSubmitting = signal(false);
  readonly isResponding = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly today = new Date().toISOString().slice(0, 10);

  readonly draft = {
    type: 'Motor' as ClaimType,
    incidentDate: '',
    description: '',
    estimatedLiability: 0,
  };

  ngOnInit(): void {
    this.roleContext.setRole('Claimant');
    this.loadProfiles();
  }

  selectProfile(event: Event): void {
    const claimantId = (event.target as HTMLSelectElement).value;
    const profile = this.profiles().find((candidate) => candidate.claimantId === claimantId);
    if (!profile) {
      this.errorMessage.set('Choose a seeded claimant profile.');
      return;
    }

    const marketCode = MARKET_CODES.find((code) => code === profile.marketCode);
    if (!marketCode) {
      this.errorMessage.set(`The seeded profile has an unsupported market: ${profile.marketCode}.`);
      return;
    }

    this.selectedProfileId.set(profile.claimantId);
    this.roleContext.setRole('Claimant');
    this.roleContext.setUserId(profile.claimantId);
    this.roleContext.setMarketCodes([marketCode]);
    this.selectedClaim.set(null);
    this.successMessage.set('');
    this.loadClaims();
  }

  selectClaim(claimId: string): void {
    const profile = this.activeProfile();
    if (!profile) {
      return;
    }

    this.errorMessage.set('');
    this.api.getClaim(claimId, profile.marketCode).subscribe({
      next: (claim) => this.selectedClaim.set(claim),
      error: (error: unknown) => this.showError(error),
    });
  }

  submitClaim(form: NgForm): void {
    const profile = this.activeProfile();
    if (!profile || !form.valid) {
      form.control.markAllAsTouched();
      return;
    }

    const marketCode = MARKET_CODES.find((code) => code === profile.marketCode);
    if (!marketCode) {
      this.errorMessage.set(`The seeded profile has an unsupported market: ${profile.marketCode}.`);
      return;
    }

    const request: SubmitClaimRequest = {
      marketCode,
      type: this.draft.type,
      claimantId: profile.claimantId,
      incidentDate: new Date(`${this.draft.incidentDate}T00:00:00Z`).toISOString(),
      description: this.draft.description.trim(),
      estimatedLiability: Number(this.draft.estimatedLiability),
    };

    this.errorMessage.set('');
    this.successMessage.set('');
    this.isSubmitting.set(true);
    this.api.submitClaim(request).subscribe({
      next: (claim) => {
        this.isSubmitting.set(false);
        this.selectedClaim.set(claim);
        this.successMessage.set(`Claim ${claim.referenceNumber} was submitted.`);
        this.draft.incidentDate = '';
        this.draft.description = '';
        this.draft.estimatedLiability = 0;
        form.resetForm({ type: 'Motor', estimatedLiability: 0 });
        this.loadClaims();
      },
      error: (error: unknown) => {
        this.isSubmitting.set(false);
        this.showError(error);
      },
    });
  }

  updateResponse(informationRequestId: string, event: Event): void {
    const value = (event.target as HTMLTextAreaElement).value;
    this.responseDrafts.update((drafts) => ({ ...drafts, [informationRequestId]: value }));
  }

  provideInformation(informationRequestId: string): void {
    const claim = this.selectedClaim();
    const profile = this.activeProfile();
    const response = this.responseDrafts()[informationRequestId]?.trim();
    if (!claim || !profile || !response) {
      return;
    }

    this.errorMessage.set('');
    this.successMessage.set('');
    this.isResponding.set(true);
    this.api
      .provideInformation(claim.claimId, profile.marketCode, informationRequestId, response)
      .subscribe({
        next: (updatedClaim) => {
          this.isResponding.set(false);
          this.selectedClaim.set(updatedClaim);
          this.responseDrafts.update((drafts) => {
            const nextDrafts = { ...drafts };
            delete nextDrafts[informationRequestId];
            return nextDrafts;
          });
          this.successMessage.set('Your information was sent to the claims officer.');
          this.loadClaims();
        },
        error: (error: unknown) => {
          this.isResponding.set(false);
          this.showError(error);
        },
      });
  }

  responseFor(informationRequestId: string): string {
    return this.responseDrafts()[informationRequestId] ?? '';
  }

  private loadProfiles(): void {
    this.isLoadingProfiles.set(true);
    this.errorMessage.set('');
    this.api.getDemoClaimants().subscribe({
      next: (profiles) => {
        this.profiles.set(profiles);
        this.isLoadingProfiles.set(false);
        const preferred = profiles.find((profile) => profile.marketCode === 'TH') ?? profiles[0];
        if (preferred) {
          this.selectProfileById(preferred.claimantId);
        }
      },
      error: (error: unknown) => {
        this.isLoadingProfiles.set(false);
        this.showError(error);
      },
    });
  }

  private selectProfileById(claimantId: string): void {
    const profile = this.profiles().find((candidate) => candidate.claimantId === claimantId);
    if (!profile) {
      return;
    }

    const marketCode = MARKET_CODES.find((code) => code === profile.marketCode);
    if (!marketCode) {
      this.showError(new Error(`Unsupported seeded market: ${profile.marketCode}.`));
      return;
    }

    this.selectedProfileId.set(profile.claimantId);
    this.roleContext.setUserId(profile.claimantId);
    this.roleContext.setMarketCodes([marketCode]);
    this.loadClaims();
  }

  private loadClaims(): void {
    const profile = this.activeProfile();
    if (!profile) {
      return;
    }

    this.isLoadingClaims.set(true);
    this.errorMessage.set('');
    this.api.getClaimantClaims(profile.marketCode).subscribe({
      next: (page) => {
        this.claims.set(page.items);
        this.isLoadingClaims.set(false);
      },
      error: (error: unknown) => {
        this.isLoadingClaims.set(false);
        this.showError(error);
      },
    });
  }

  private showError(error: unknown): void {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error;
      if (typeof problem === 'object' && problem !== null) {
        const detail = 'detail' in problem ? problem.detail : undefined;
        const title = 'title' in problem ? problem.title : undefined;
        if (typeof detail === 'string' && detail.trim()) {
          this.errorMessage.set(detail);
          return;
        }
        if (typeof title === 'string' && title.trim()) {
          this.errorMessage.set(title);
          return;
        }
      }

      this.errorMessage.set(error.message);
      return;
    }

    if (error instanceof Error) {
      this.errorMessage.set(error.message);
      return;
    }

    this.errorMessage.set('The request could not be completed. Check the local API and try again.');
  }
}
