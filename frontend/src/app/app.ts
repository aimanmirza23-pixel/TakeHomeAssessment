import { Component, inject } from '@angular/core';
import { APP_ENVIRONMENT } from './core/app-environment';
import {
  MARKET_CODES,
  MarketCode,
  RoleContextService,
  UserRole,
  USER_ROLES,
} from './core/role-context.service';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly roleContext = inject(RoleContextService);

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
  }

  updateUserId(event: Event): void {
    this.roleContext.setUserId((event.target as HTMLInputElement).value);
  }

  toggleMarket(marketCode: MarketCode): void {
    this.roleContext.toggleMarket(marketCode);
  }
}
