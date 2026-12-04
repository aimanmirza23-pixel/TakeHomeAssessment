import type {
  AssessClaimRequest,
  ClaimStatus as OpenApiClaimStatus,
  ClaimType as OpenApiClaimType,
  DecideClaimRequest,
  DecisionOutcome as OpenApiDecisionOutcome,
  RequestInformationRequest,
  SubmitClaimRequest,
} from './generated';

export type ClaimType = OpenApiClaimType;
export type ClaimStatus = OpenApiClaimStatus;
export type DecisionOutcome = OpenApiDecisionOutcome;
export type { AssessClaimRequest, DecideClaimRequest, RequestInformationRequest, SubmitClaimRequest };

export interface DemoClaimantProfileDto {
  claimantId: string;
  fullName: string;
  marketCode: string;
}

export interface ClaimSummaryDto {
  claimId: string;
  referenceNumber: string;
  marketCode: string;
  type: ClaimType;
  status: ClaimStatus;
  incidentDate: string;
  reportedAt: string;
  estimatedLiability: number;
  reserveAmount: number;
  assignedOfficerId: string | null;
}

export interface InformationRequestDto {
  informationRequestId: string;
  question: string;
  response: string | null;
  requestedAt: string;
  respondedAt: string | null;
  requestedByOfficerId: string;
}

export interface AssessmentDto {
  notes: string;
  recommendedAmount: number;
  assessedByOfficerId: string;
  assessedAt: string;
}

export interface DecisionDto {
  outcome: DecisionOutcome;
  amount: number;
  reason: string;
  decidedByOfficerId: string;
  decidedAt: string;
}

export interface ClaimDetailsDto extends ClaimSummaryDto {
  claimantId: string;
  description: string;
  informationRequests: InformationRequestDto[];
  assessment: AssessmentDto | null;
  decision: DecisionDto | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface WorkloadSummaryDto {
  marketCode: string;
  status: ClaimStatus;
  claimCount: number;
}

export interface LiabilityExposureDto {
  marketCode: string;
  currency: string;
  outstandingReserve: number;
  openClaimCount: number;
}

export interface OfficerWorkloadQuery {
  marketCode: string;
  page: number;
  pageSize: number;
  status?: ClaimStatus;
  assignedOfficerId?: string;
}
