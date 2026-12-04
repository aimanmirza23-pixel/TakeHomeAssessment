import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_ENVIRONMENT } from '../core/app-environment';
import {
  ClaimDetailsDto,
  AssessClaimRequest,
  DecideClaimRequest,
  DemoClaimantProfileDto,
  LiabilityExposureDto,
  OfficerWorkloadQuery,
  PagedResult,
  ClaimSummaryDto,
  RequestInformationRequest,
  SubmitClaimRequest,
  WorkloadSummaryDto,
} from './claims-api.models';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(APP_ENVIRONMENT).apiBaseUrl.replace(/\/$/, '');

  getDemoClaimants(): Observable<DemoClaimantProfileDto[]> {
    return this.http.get<DemoClaimantProfileDto[]>(`${this.baseUrl}/demo/claimants`);
  }

  getClaimantClaims(marketCode: string): Observable<PagedResult<ClaimSummaryDto>> {
    const params = new HttpParams()
      .set('marketCode', marketCode)
      .set('page', 1)
      .set('pageSize', 20);
    return this.http.get<PagedResult<ClaimSummaryDto>>(`${this.baseUrl}/claims`, { params });
  }

  getClaim(claimId: string, marketCode: string): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.get<ClaimDetailsDto>(`${this.baseUrl}/claims/${claimId}`, { params });
  }

  submitClaim(request: SubmitClaimRequest): Observable<ClaimDetailsDto> {
    return this.http.post<ClaimDetailsDto>(`${this.baseUrl}/claims`, request, {
      headers: this.idempotencyHeaders(),
    });
  }

  provideInformation(
    claimId: string,
    marketCode: string,
    informationRequestId: string,
    response: string,
  ): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.post<ClaimDetailsDto>(
      `${this.baseUrl}/claims/${claimId}/information-responses`,
      { informationRequestId, response },
      { headers: this.idempotencyHeaders(), params },
    );
  }

  getWorkload(query: OfficerWorkloadQuery): Observable<PagedResult<ClaimSummaryDto>> {
    let params = new HttpParams()
      .set('marketCode', query.marketCode)
      .set('page', query.page)
      .set('pageSize', query.pageSize);
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.assignedOfficerId) {
      params = params.set('assignedOfficerId', query.assignedOfficerId);
    }

    return this.http.get<PagedResult<ClaimSummaryDto>>(`${this.baseUrl}/workload`, { params });
  }

  getWorkloadSummary(marketCodes: string[]): Observable<WorkloadSummaryDto[]> {
    const params = new HttpParams().set('marketCodes', marketCodes.join(','));
    return this.http.get<WorkloadSummaryDto[]>(`${this.baseUrl}/workload/summary`, { params });
  }

  getLiabilityExposure(marketCodes: string[]): Observable<LiabilityExposureDto[]> {
    const params = new HttpParams().set('marketCodes', marketCodes.join(','));
    return this.http.get<LiabilityExposureDto[]>(`${this.baseUrl}/liability-exposure`, { params });
  }

  assignClaim(claimId: string, marketCode: string): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.post<ClaimDetailsDto>(`${this.baseUrl}/claims/${claimId}/assign`, null, {
      headers: this.idempotencyHeaders(),
      params,
    });
  }

  requestInformation(
    claimId: string,
    marketCode: string,
    request: RequestInformationRequest,
  ): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.post<ClaimDetailsDto>(
      `${this.baseUrl}/claims/${claimId}/information-requests`,
      request,
      { headers: this.idempotencyHeaders(), params },
    );
  }

  assessClaim(
    claimId: string,
    marketCode: string,
    request: AssessClaimRequest,
  ): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.post<ClaimDetailsDto>(
      `${this.baseUrl}/claims/${claimId}/assess`,
      request,
      { headers: this.idempotencyHeaders(), params },
    );
  }

  decideClaim(
    claimId: string,
    marketCode: string,
    request: DecideClaimRequest,
  ): Observable<ClaimDetailsDto> {
    const params = new HttpParams().set('marketCode', marketCode);
    return this.http.post<ClaimDetailsDto>(
      `${this.baseUrl}/claims/${claimId}/decide`,
      request,
      { headers: this.idempotencyHeaders(), params },
    );
  }

  private idempotencyHeaders(): HttpHeaders {
    return new HttpHeaders({ 'Idempotency-Key': crypto.randomUUID() });
  }
}
