import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ClaimsApiService } from '../../api/claims-api.service';
import { RoleContextService } from '../../core/role-context.service';
import { ClaimantComponent } from './claimant.component';

describe('ClaimantComponent', () => {
  it('selects a seeded profile and scopes claimant requests to its market', async () => {
    const api = {
      getDemoClaimants: vi.fn().mockReturnValue(
        of([
          {
            claimantId: '00000000-0000-0000-0000-000000000001',
            fullName: 'Sample Claimant Thailand',
            marketCode: 'TH',
          },
        ]),
      ),
      getClaimantClaims: vi.fn().mockReturnValue(
        of({ items: [], page: 1, pageSize: 20, totalCount: 0 }),
      ),
      getClaim: vi.fn(),
      submitClaim: vi.fn(),
      provideInformation: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ClaimantComponent],
      providers: [{ provide: ClaimsApiService, useValue: api }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ClaimantComponent);
    fixture.detectChanges();

    const context = TestBed.inject(RoleContextService).context();
    expect(api.getClaimantClaims).toHaveBeenCalledWith('TH');
    expect(context.role).toBe('Claimant');
    expect(context.userId).toBe('00000000-0000-0000-0000-000000000001');
    expect(context.marketCodes).toEqual(['TH']);
    expect(fixture.nativeElement.textContent).toContain('Sample Claimant Thailand');
  });

  it('shows the final decision when the claimant opens a decided claim', async () => {
    const claimId = '11111111-1111-1111-1111-111111111111';
    const claimantId = '00000000-0000-0000-0000-000000000001';
    const summary = {
      claimId,
      referenceNumber: 'TH-M-DEMO-0001',
      marketCode: 'TH',
      type: 'Motor' as const,
      status: 'Settled' as const,
      incidentDate: '2026-11-20T00:00:00Z',
      reportedAt: '2026-11-21T09:00:00Z',
      estimatedLiability: 5000,
      reserveAmount: 0,
      assignedOfficerId: 'officer-th-demo',
    };
    const details = {
      ...summary,
      claimantId,
      description: 'Sample motor claim for Thailand.',
      informationRequests: [],
      assessment: null,
      decision: {
        outcome: 'Settled' as const,
        amount: 4200,
        reason: 'Repair estimate accepted.',
        decidedByOfficerId: 'officer-th-demo',
        decidedAt: '2026-12-04T10:00:00Z',
      },
    };
    const api = {
      getDemoClaimants: vi.fn().mockReturnValue(
        of([{ claimantId, fullName: 'Sample Claimant Thailand', marketCode: 'TH' }]),
      ),
      getClaimantClaims: vi.fn().mockReturnValue(
        of({ items: [summary], page: 1, pageSize: 20, totalCount: 1 }),
      ),
      getClaim: vi.fn().mockReturnValue(of(details)),
      submitClaim: vi.fn(),
      provideInformation: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [ClaimantComponent],
      providers: [{ provide: ClaimsApiService, useValue: api }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ClaimantComponent);
    fixture.detectChanges();
    fixture.componentInstance.selectClaim(claimId);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Final decision');
    expect(text).toContain('Settled');
    expect(text).toContain('4,200.00');
    expect(text).toContain('Repair estimate accepted.');
  });
});
