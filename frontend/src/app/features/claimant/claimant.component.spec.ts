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
});
