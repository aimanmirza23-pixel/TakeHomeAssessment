import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_ENVIRONMENT } from '../core/app-environment';
import {
  ClaimDetailsDto,
  DemoClaimantProfileDto,
  PagedResult,
  ClaimSummaryDto,
  SubmitClaimRequest,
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

  private idempotencyHeaders(): HttpHeaders {
    return new HttpHeaders({ 'Idempotency-Key': crypto.randomUUID() });
  }
}
