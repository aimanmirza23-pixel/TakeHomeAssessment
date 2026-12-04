import { Component, inject } from '@angular/core';
import { APP_ENVIRONMENT } from './core/app-environment';
import {
  MARKET_CODES,
  MarketCode,
  RoleContextService,
  UserRole,
  USER_ROLES,
} from './core/role-context.service';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly roleContext = inject(RoleContextService);
  private readonly router = inject(Router);

  readonly context = this.roleContext.context;
  readonly roles = USER_ROLES;
  readonly markets = MARKET_CODES;
  readonly apiBaseUrl = inject(APP_ENVIRONMENT).apiBaseUrl;

  activateRole(role: UserRole): void {
    this.roleContext.setRole(role);
  }

  updateRole(event: Event): void {
    const selectedRole = USER_ROLES.find(
      (candidate) => candidate === (event.target as HTMLSelectElement).value,
    );
    if (!selectedRole) {
      throw new Error('Unsupported role selection.');
    }

    this.roleContext.setRole(selectedRole);
    void this.router.navigateByUrl(this.roleRoute(selectedRole));
  }

  roleLabel(role: UserRole): string {
    switch (role) {
      case 'Claimant':
        return 'Claimant';
      case 'ClaimsOfficer':
        return 'Claims officer';
      case 'Manager':
        return 'Regional manager';
    }
  }

  updateUserId(event: Event): void {
    this.roleContext.setUserId((event.target as HTMLInputElement).value);
  }

  toggleMarket(marketCode: MarketCode): void {
    this.roleContext.toggleMarket(marketCode);
  }

  private roleRoute(role: UserRole): string {
    switch (role) {
      case 'Claimant':
        return '/claimant';
      case 'ClaimsOfficer':
        return '/officer';
      case 'Manager':
        return '/manager';
    }
  }
}
