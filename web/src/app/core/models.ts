export type ClaimStatus =
  | 'Submitted'
  | 'UnderReview'
  | 'InformationRequested'
  | 'Assessed'
  | 'Settled'
  | 'Rejected';

export type ClaimType = 'Motor' | 'Property';

export type DecisionOutcome = 'Settled' | 'Rejected';

export interface PersonRef {
  id: string;
  name: string;
}

export interface InformationRequest {
  id: string;
  question: string;
  requestedBy: string;
  requestedAt: string;
  response: string | null;
  respondedAt: string | null;
  isOpen: boolean;
}

export interface TimelineEntry {
  id: string;
  event: string;
  detail: string | null;
  actor: string;
  at: string;
}

export interface ClaimEvidence {
  id: string;
  fileName: string;
  length: number;
  uploadedBy: string;
  uploadedAt: string;
  informationRequestId: string | null;
  downloadUrl: string;
}

export interface Assessment {
  assessedAmount: number;
  notes: string;
  assessedAt: string;
}

export interface Decision {
  outcome: DecisionOutcome;
  reason: string;
  decidedAt: string;
}

export interface ClaimSummary {
  id: string;
  referenceNumber: string;
  status: ClaimStatus;
  type: ClaimType;
  marketCode: string;
  currency: string;
  claimantName: string;
  assignedOfficerName: string | null;
  estimatedLiability: number;
  reportedAt: string;
  ageDays: number;
}

export interface ClaimDetail {
  id: string;
  referenceNumber: string;
  status: ClaimStatus;
  type: ClaimType;
  marketCode: string;
  currency: string;
  claimant: PersonRef;
  assignedOfficer: PersonRef | null;
  incidentDate: string;
  description: string;
  estimatedLiability: number;
  reserveAmount: number;
  reportedAt: string;
  updatedAt: string;
  assessment: Assessment | null;
  decision: Decision | null;
  informationRequests: InformationRequest[];
  evidence: ClaimEvidence[];
  timeline: TimelineEntry[];
}

export interface OfficerWorkload {
  officerId: string;
  name: string;
  marketCode: string;
  assignedOpen: number;
  inReview: number;
  awaitingInformation: number;
  assessed: number;
  decidedLast7Days: number;
  oldestOpenDays: number;
}

export interface WorkloadSummary {
  unassigned: number;
  totalOpen: number;
  officers: OfficerWorkload[];
}

export interface StatusCount {
  status: ClaimStatus;
  count: number;
}

export interface MarketExposure {
  marketCode: string;
  currency: string;
  openClaims: number;
  estimatedExposure: number;
  reserveAmount: number;
}

export interface ManagerSummary {
  totalClaims: number;
  openClaims: number;
  unassigned: number;
  awaitingInformation: number;
  settled: number;
  rejected: number;
  statusCounts: StatusCount[];
  exposureByMarket: MarketExposure[];
}

export interface SubmitClaimRequest {
  claimantId: string;
  marketCode: string;
  type: ClaimType;
  incidentDate: string;
  description: string;
  estimatedLiability: number;
}

export interface ProvideInformationRequest {
  claimantId: string;
  informationRequestId: string;
  response: string;
}
