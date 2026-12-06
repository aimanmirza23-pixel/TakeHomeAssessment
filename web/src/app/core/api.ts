import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ClaimDetail,
  ClaimStatus,
  ClaimSummary,
  DecisionOutcome,
  ManagerSummary,
  ProvideInformationRequest,
  SubmitClaimRequest,
  WorkloadSummary,
} from './models';

export interface QueueFilters {
  status?: ClaimStatus | '';
  marketCode?: string;
  assignedOfficerId?: string;
  unassigned?: boolean;
}

@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  getClaim(id: string): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`${this.base}/claims/${id}`);
  }

  getClaimantClaims(claimantId: string): Observable<ClaimSummary[]> {
    return this.http.get<ClaimSummary[]>(`${this.base}/claimants/${claimantId}/claims`);
  }

  submitClaim(body: SubmitClaimRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims`, body);
  }

  provideInformation(claimId: string, body: ProvideInformationRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(
      `${this.base}/claims/${claimId}/information-responses`,
      body,
    );
  }

  getQueue(filters: QueueFilters): Observable<ClaimSummary[]> {
    let params = new HttpParams();

    if (filters.status) {
      params = params.set('status', filters.status);
    }
    if (filters.marketCode) {
      params = params.set('marketCode', filters.marketCode);
    }
    if (filters.assignedOfficerId) {
      params = params.set('assignedOfficerId', filters.assignedOfficerId);
    }
    if (filters.unassigned) {
      params = params.set('unassigned', 'true');
    }

    return this.http.get<ClaimSummary[]>(`${this.base}/claims`, { params });
  }

  assign(claimId: string, officerId: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${claimId}/assign`, { officerId });
  }

  requestInformation(claimId: string, officerId: string, question: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${claimId}/information-requests`, {
      officerId,
      question,
    });
  }

  assess(claimId: string, officerId: string, amount: number, notes: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${claimId}/assess`, {
      officerId,
      assessedAmount: amount,
      notes,
    });
  }

  decide(
    claimId: string,
    officerId: string,
    outcome: DecisionOutcome,
    reason: string,
  ): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${claimId}/decide`, {
      officerId,
      outcome,
      reason,
    });
  }

  watchClaim(claimId: string): Observable<void> {
    return new Observable<void>((subscriber) => {
      const source = new EventSource(`/api/claims/${claimId}/events`);
      const onUpdated = () => subscriber.next();

      source.addEventListener('claim-updated', onUpdated);

      // EventSource reconnects on its own after transient failures. Closing the observable
      // is the component's job when it moves to another claim.
      return () => {
        source.removeEventListener('claim-updated', onUpdated);
        source.close();
      };
    });
  }

  watchPortfolio(): Observable<void> {
    return new Observable<void>((subscriber) => {
      const source = new EventSource(`${this.base}/events/claims`);
      const onUpdated = () => subscriber.next();

      source.addEventListener('claim-updated', onUpdated);

      return () => {
        source.removeEventListener('claim-updated', onUpdated);
        source.close();
      };
    });
  }

  getWorkload(): Observable<WorkloadSummary> {
    return this.http.get<WorkloadSummary>(`${this.base}/workload`);
  }

  getManagerSummary(): Observable<ManagerSummary> {
    return this.http.get<ManagerSummary>(`${this.base}/manager/summary`);
  }
}
