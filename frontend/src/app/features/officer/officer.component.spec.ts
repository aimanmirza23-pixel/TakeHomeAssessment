import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ClaimsApiService } from '../../api/claims-api.service';
import { RoleContextService } from '../../core/role-context.service';
import { OfficerComponent } from './officer.component';

describe('OfficerComponent', () => {
  it('sets a local officer context and loads market-scoped work and summary', async () => {
    const api = {
      getWorkload: vi.fn().mockReturnValue(
        of({ items: [], page: 1, pageSize: 10, totalCount: 0 }),
      ),
      getWorkloadSummary: vi.fn().mockReturnValue(of([])),
      getClaim: vi.fn(),
      assignClaim: vi.fn(),
      requestInformation: vi.fn(),
      assessClaim: vi.fn(),
      decideClaim: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [OfficerComponent],
      providers: [{ provide: ClaimsApiService, useValue: api }],
    }).compileComponents();

    const fixture = TestBed.createComponent(OfficerComponent);
    fixture.detectChanges();

    const context = TestBed.inject(RoleContextService).context();
    expect(api.getWorkload).toHaveBeenCalledWith({
      marketCode: 'TH',
      page: 1,
      pageSize: 10,
    });
    expect(api.getWorkloadSummary).toHaveBeenCalledWith(['TH']);
    expect(context.role).toBe('ClaimsOfficer');
    expect(context.userId).toBe('officer-th-demo');
    expect(context.marketCodes).toEqual(['TH']);
    expect(fixture.nativeElement.textContent).toContain('Team performance');

    fixture.componentInstance.useMyQueue();
    expect(api.getWorkload).toHaveBeenCalledWith(
      expect.objectContaining({ assignedOfficerId: 'officer-th-demo' }),
    );
  });
});
