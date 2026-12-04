import { TestBed } from '@angular/core/testing';
import { RoleContextService } from './role-context.service';

describe('RoleContextService', () => {
  let service: RoleContextService;

  beforeEach(() => {
    service = TestBed.inject(RoleContextService);
  });

  it('starts in the claimant context for the Thailand demo market', () => {
    expect(service.context()).toEqual({
      role: 'Claimant',
      userId: '',
      marketCodes: ['TH'],
    });
  });

  it('updates role, user ID, and selected markets without duplicate market codes', () => {
    service.setRole('Manager');
    service.setUserId('manager-demo-1');
    service.toggleMarket('SG');
    service.toggleMarket('SG');

    expect(service.context()).toEqual({
      role: 'Manager',
      userId: 'manager-demo-1',
      marketCodes: ['TH'],
    });
  });

  it('keeps at least one market selected for API requests', () => {
    service.toggleMarket('TH');

    expect(service.context().marketCodes).toEqual(['TH']);
  });
});
