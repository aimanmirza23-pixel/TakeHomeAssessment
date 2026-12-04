import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ClaimsApiService } from '../../api/claims-api.service';
import { MARKET_CODES, RoleContextService } from '../../core/role-context.service';
import { ManagerComponent } from './manager.component';

describe('ManagerComponent', () => {
  it('loads the regional view for all six markets without combining currencies', async () => {
    const api = {
      getLiabilityExposure: vi.fn().mockReturnValue(
        of([
          {
            marketCode: 'TH',
            currency: 'THB',
            outstandingReserve: 5000,
            openClaimCount: 1,
          },
        ]),
      ),
      getWorkloadSummary: vi.fn().mockReturnValue(
        of([{ marketCode: 'TH', status: 'Submitted', claimCount: 1 }]),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [ManagerComponent],
      providers: [{ provide: ClaimsApiService, useValue: api }],
    }).compileComponents();

    const fixture = TestBed.createComponent(ManagerComponent);
    fixture.detectChanges();

    const context = TestBed.inject(RoleContextService).context();
    expect(api.getLiabilityExposure).toHaveBeenCalledWith([...MARKET_CODES]);
    expect(api.getWorkloadSummary).toHaveBeenCalledWith([...MARKET_CODES]);
    expect(context.role).toBe('Manager');
    expect(context.userId).toBe('regional-manager-demo');
    expect(context.marketCodes).toEqual([...MARKET_CODES]);
    expect(fixture.nativeElement.textContent).toContain('THB outstanding reserve');
  });
});
