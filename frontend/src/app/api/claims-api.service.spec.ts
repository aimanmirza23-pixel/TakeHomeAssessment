import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppEnvironment, APP_ENVIRONMENT } from '../core/app-environment';
import { apiContextInterceptor } from '../core/api-context.interceptor';
import { ClaimsApiService } from './claims-api.service';

describe('ClaimsApiService', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiContextInterceptor])),
        provideHttpClientTesting(),
        {
          provide: APP_ENVIRONMENT,
          useValue: {
            production: false,
            apiBaseUrl: '/api',
            developmentRoleHeaders: true,
          } satisfies AppEnvironment,
        },
      ],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('uses the generated endpoint and validates response fields into the app model', () => {
    let response: unknown;
    TestBed.inject(ClaimsApiService)
      .getClaimantClaims('TH')
      .subscribe((result) => (response = result));

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/claims',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('marketCode')).toBe('TH');
    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.get('pageSize')).toBe('20');
    request.flush({
      items: [
        {
          claimId: 'claim-123',
          referenceNumber: 'TH-2026-0001',
          marketCode: 'TH',
          type: 'Motor',
          status: 'Submitted',
          incidentDate: '2026-12-01',
          reportedAt: '2026-12-02T10:00:00Z',
          estimatedLiability: 1200,
          reserveAmount: 1200,
          assignedOfficerId: null,
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
    });

    expect(response).toEqual({
      items: [
        {
          claimId: 'claim-123',
          referenceNumber: 'TH-2026-0001',
          marketCode: 'TH',
          type: 'Motor',
          status: 'Submitted',
          incidentDate: '2026-12-01',
          reportedAt: '2026-12-02T10:00:00Z',
          estimatedLiability: 1200,
          reserveAmount: 1200,
          assignedOfficerId: null,
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
    });
  });

  it('surfaces incomplete API payloads instead of returning partial claims', () => {
    let errorMessage: string | undefined;
    TestBed.inject(ClaimsApiService).getClaimantClaims('TH').subscribe({
      error: (error: unknown) => {
        errorMessage = error instanceof Error ? error.message : undefined;
      },
    });

    TestBed.inject(HttpTestingController)
      .expectOne((candidate) => candidate.url === '/api/claims')
      .flush({
        items: [{}],
        page: 1,
        pageSize: 20,
        totalCount: 1,
      });

    expect(errorMessage).toBe('The API response is missing claimId.');
  });

  it('maps the final decision so claimant and officer views can render it', () => {
    let response: unknown;
    TestBed.inject(ClaimsApiService)
      .getClaim('claim-123', 'TH')
      .subscribe((result) => (response = result));

    const request = TestBed.inject(HttpTestingController).expectOne(
      (candidate) => candidate.url === '/api/claims/claim-123',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('marketCode')).toBe('TH');
    request.flush({
      claimId: 'claim-123',
      referenceNumber: 'TH-2026-0001',
      marketCode: 'TH',
      type: 'Motor',
      status: 'Settled',
      claimantId: 'claimant-123',
      incidentDate: '2026-12-01',
      reportedAt: '2026-12-02T10:00:00Z',
      description: 'Sample claim',
      estimatedLiability: 5000,
      reserveAmount: 0,
      assignedOfficerId: 'officer-th-demo',
      informationRequests: [],
      assessment: {
        notes: 'Repair estimate reviewed.',
        recommendedAmount: 4200,
        assessedByOfficerId: 'officer-th-demo',
        assessedAt: '2026-12-04T09:00:00Z',
      },
      decision: {
        outcome: 'Settled',
        amount: 4200,
        reason: 'Repair estimate accepted.',
        decidedByOfficerId: 'officer-th-demo',
        decidedAt: '2026-12-04T10:00:00Z',
      },
    });

    expect(response).toMatchObject({
      status: 'Settled',
      assessment: { recommendedAmount: 4200 },
      decision: {
        outcome: 'Settled',
        amount: 4200,
        reason: 'Repair estimate accepted.',
        decidedByOfficerId: 'officer-th-demo',
      },
    });
  });
});
