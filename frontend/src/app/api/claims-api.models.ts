export type ClaimType = 'Motor' | 'Property';

export type ClaimStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'InformationRequested'
  | 'Assessed'
  | 'Settled'
  | 'Rejected';

export type DecisionOutcome = 'Settled' | 'Rejected';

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

export interface ClaimDetailsDto extends ClaimSummaryDto {
  claimantId: string;
  description: string;
  informationRequests: InformationRequestDto[];
  assessment: {
    notes: string;
    recommendedAmount: number;
    assessedByOfficerId: string;
    assessedAt: string;
  } | null;
  decision: {
    outcome: DecisionOutcome;
    amount: number;
    reason: string;
    decidedByOfficerId: string;
    decidedAt: string;
  } | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface SubmitClaimRequest {
  marketCode: string;
  type: ClaimType;
  claimantId: string;
  incidentDate: string;
  description: string;
  estimatedLiability: number;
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

export interface RequestInformationRequest {
  question: string;
}

export interface AssessClaimRequest {
  notes: string;
  recommendedAmount: number;
}

export interface DecideClaimRequest {
  outcome: DecisionOutcome;
  amount: number;
  reason: string;
}
