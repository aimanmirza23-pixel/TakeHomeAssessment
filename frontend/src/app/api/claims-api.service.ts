import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import {
  AssessClaimRequest,
  AssessmentDto,
  ClaimDetailsDto,
  ClaimSummaryDto,
  DecideClaimRequest,
  DecisionDto,
  DemoClaimantProfileDto,
  InformationRequestDto,
  LiabilityExposureDto,
  OfficerWorkloadQuery,
  PagedResult,
  RequestInformationRequest,
  SubmitClaimRequest,
  WorkloadSummaryDto,
} from './claims-api.models';
import {
  Api,
  assessClaim,
  assignClaim,
  decideClaim,
  getClaimById,
  getClaimantClaims,
  getClaimWorkload,
  getDemoClaimants,
  getLiabilityExposure,
  getWorkloadSummary,
  provideClaimInformation,
  requestClaimInformation,
  submitClaim,
} from './generated';
import type {
  AssessmentDto as OpenApiAssessmentDto,
  ClaimDetailsDto as OpenApiClaimDetailsDto,
  ClaimSummaryDto as OpenApiClaimSummaryDto,
  ClaimSummaryDtoPagedResult,
  DecisionDto as OpenApiDecisionDto,
  DemoClaimantProfileDto as OpenApiDemoClaimantProfileDto,
  InformationRequestDto as OpenApiInformationRequestDto,
  LiabilityExposureDto as OpenApiLiabilityExposureDto,
  WorkloadSummaryDto as OpenApiWorkloadSummaryDto,
} from './generated';

function required<T>(value: T | null | undefined, field: string): T {
  if (value === undefined || value === null) {
    throw new Error(`The API response is missing ${field}.`);
  }
  return value;
}

function requiredNullable(value: string | null | undefined, field: string): string | null {
  if (value === undefined) {
    throw new Error(`The API response is missing ${field}.`);
  }
  return value;
}

function mapClaimSummary(claim: OpenApiClaimSummaryDto): ClaimSummaryDto {
  return {
    claimId: required(claim.claimId, 'claimId'),
    referenceNumber: required(claim.referenceNumber, 'referenceNumber'),
    marketCode: required(claim.marketCode, 'marketCode'),
    type: required(claim.type, 'type'),
    status: required(claim.status, 'status'),
    incidentDate: required(claim.incidentDate, 'incidentDate'),
    reportedAt: required(claim.reportedAt, 'reportedAt'),
    estimatedLiability: required(claim.estimatedLiability, 'estimatedLiability'),
    reserveAmount: required(claim.reserveAmount, 'reserveAmount'),
    assignedOfficerId: requiredNullable(claim.assignedOfficerId, 'assignedOfficerId'),
  };
}

function mapInformationRequest(request: OpenApiInformationRequestDto): InformationRequestDto {
  return {
    informationRequestId: required(request.informationRequestId, 'informationRequestId'),
    question: required(request.question, 'question'),
    response: requiredNullable(request.response, 'response'),
    requestedAt: required(request.requestedAt, 'requestedAt'),
    respondedAt: requiredNullable(request.respondedAt, 'respondedAt'),
    requestedByOfficerId: required(request.requestedByOfficerId, 'requestedByOfficerId'),
  };
}

function mapAssessment(assessment: OpenApiAssessmentDto): AssessmentDto {
  return {
    notes: required(assessment.notes, 'assessment.notes'),
    recommendedAmount: required(assessment.recommendedAmount, 'assessment.recommendedAmount'),
    assessedByOfficerId: required(assessment.assessedByOfficerId, 'assessment.assessedByOfficerId'),
    assessedAt: required(assessment.assessedAt, 'assessment.assessedAt'),
  };
}

function mapDecision(decision: OpenApiDecisionDto): DecisionDto {
  return {
    outcome: required(decision.outcome, 'decision.outcome'),
    amount: required(decision.amount, 'decision.amount'),
    reason: required(decision.reason, 'decision.reason'),
    decidedByOfficerId: required(decision.decidedByOfficerId, 'decision.decidedByOfficerId'),
    decidedAt: required(decision.decidedAt, 'decision.decidedAt'),
  };
}

function mapClaimDetails(claim: OpenApiClaimDetailsDto): ClaimDetailsDto {
  const informationRequests = required(claim.informationRequests, 'informationRequests');
  return {
    ...mapClaimSummary(claim),
    claimantId: required(claim.claimantId, 'claimantId'),
    description: required(claim.description, 'description'),
    informationRequests: informationRequests.map(mapInformationRequest),
    assessment: claim.assessment ? mapAssessment(claim.assessment) : null,
    decision: claim.decision ? mapDecision(claim.decision) : null,
  };
}

function mapPage(page: ClaimSummaryDtoPagedResult): PagedResult<ClaimSummaryDto> {
  const items = required(page.items, 'items');
  return {
    items: items.map(mapClaimSummary),
    page: required(page.page, 'page'),
    pageSize: required(page.pageSize, 'pageSize'),
    totalCount: required(page.totalCount, 'totalCount'),
  };
}

function mapDemoProfile(profile: OpenApiDemoClaimantProfileDto): DemoClaimantProfileDto {
  return {
    claimantId: required(profile.claimantId, 'claimantId'),
    fullName: required(profile.fullName, 'fullName'),
    marketCode: required(profile.marketCode, 'marketCode'),
  };
}

function mapWorkloadSummary(summary: OpenApiWorkloadSummaryDto): WorkloadSummaryDto {
  return {
    marketCode: required(summary.marketCode, 'marketCode'),
    status: required(summary.status, 'status'),
    claimCount: required(summary.claimCount, 'claimCount'),
  };
}

function mapLiabilityExposure(exposure: OpenApiLiabilityExposureDto): LiabilityExposureDto {
  return {
    marketCode: required(exposure.marketCode, 'marketCode'),
    currency: required(exposure.currency, 'currency'),
    outstandingReserve: required(exposure.outstandingReserve, 'outstandingReserve'),
    openClaimCount: required(exposure.openClaimCount, 'openClaimCount'),
  };
}

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly api = inject(Api);

  getDemoClaimants(): Observable<DemoClaimantProfileDto[]> {
    return this.api.invoke(getDemoClaimants).pipe(map((profiles) => profiles.map(mapDemoProfile)));
  }

  getClaimantClaims(marketCode: string): Observable<PagedResult<ClaimSummaryDto>> {
    return this.api
      .invoke(getClaimantClaims, { marketCode, page: 1, pageSize: 20 })
      .pipe(map(mapPage));
  }

  getClaim(claimId: string, marketCode: string): Observable<ClaimDetailsDto> {
    return this.api
      .invoke(getClaimById, { claimId, marketCode })
      .pipe(map(mapClaimDetails));
  }

  submitClaim(request: SubmitClaimRequest): Observable<ClaimDetailsDto> {
    return this.api.invoke(submitClaim, { body: request }).pipe(map(mapClaimDetails));
  }

  provideInformation(
    claimId: string,
    marketCode: string,
    informationRequestId: string,
    response: string,
  ): Observable<ClaimDetailsDto> {
    return this.api
      .invoke(provideClaimInformation, {
        claimId,
        marketCode,
        body: { informationRequestId, response },
      })
      .pipe(map(mapClaimDetails));
  }

  getWorkload(query: OfficerWorkloadQuery): Observable<PagedResult<ClaimSummaryDto>> {
    return this.api
      .invoke(getClaimWorkload, {
        marketCode: query.marketCode,
        page: query.page,
        pageSize: query.pageSize,
        status: query.status,
        assignedOfficerId: query.assignedOfficerId,
      })
      .pipe(map(mapPage));
  }

  getWorkloadSummary(marketCodes: string[]): Observable<WorkloadSummaryDto[]> {
    return this.api
      .invoke(getWorkloadSummary, { marketCodes: marketCodes.join(',') })
      .pipe(map((summary) => summary.map(mapWorkloadSummary)));
  }

  getLiabilityExposure(marketCodes: string[]): Observable<LiabilityExposureDto[]> {
    return this.api
      .invoke(getLiabilityExposure, { marketCodes: marketCodes.join(',') })
      .pipe(map((exposure) => exposure.map(mapLiabilityExposure)));
  }

  assignClaim(claimId: string, marketCode: string): Observable<ClaimDetailsDto> {
    return this.api.invoke(assignClaim, { claimId, marketCode }).pipe(map(mapClaimDetails));
  }

  requestInformation(
    claimId: string,
    marketCode: string,
    request: RequestInformationRequest,
  ): Observable<ClaimDetailsDto> {
    return this.api
      .invoke(requestClaimInformation, { claimId, marketCode, body: request })
      .pipe(map(mapClaimDetails));
  }

  assessClaim(
    claimId: string,
    marketCode: string,
    request: AssessClaimRequest,
  ): Observable<ClaimDetailsDto> {
    return this.api
      .invoke(assessClaim, { claimId, marketCode, body: request })
      .pipe(map(mapClaimDetails));
  }

  decideClaim(
    claimId: string,
    marketCode: string,
    request: DecideClaimRequest,
  ): Observable<ClaimDetailsDto> {
    return this.api
      .invoke(decideClaim, { claimId, marketCode, body: request })
      .pipe(map(mapClaimDetails));
  }
}
