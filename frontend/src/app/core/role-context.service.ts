import { Injectable, signal } from '@angular/core';

export const USER_ROLES = ['Claimant', 'ClaimsOfficer', 'Manager'] as const;
export type UserRole = (typeof USER_ROLES)[number];

export const MARKET_CODES = ['SG', 'MY', 'TH', 'HK', 'ID', 'VN'] as const;
export type MarketCode = (typeof MARKET_CODES)[number];

export interface RoleContext {
  role: UserRole;
  userId: string;
  marketCodes: MarketCode[];
}

@Injectable({ providedIn: 'root' })
export class RoleContextService {
  private readonly state = signal<RoleContext>({
    role: 'Claimant',
    userId: '',
    marketCodes: ['TH'],
  });

  readonly context = this.state.asReadonly();

  setRole(role: UserRole): void {
    this.state.update((context) => ({ ...context, role }));
  }

  setUserId(userId: string): void {
    this.state.update((context) => ({ ...context, userId }));
  }

  setMarketCodes(marketCodes: MarketCode[]): void {
    this.state.update((context) => ({
      ...context,
      marketCodes: [...new Set(marketCodes)],
    }));
  }

  toggleMarket(marketCode: MarketCode): void {
    this.state.update((context) => {
      const marketCodes = context.marketCodes.includes(marketCode)
        ? context.marketCodes.filter((code) => code !== marketCode)
        : [...context.marketCodes, marketCode];

      // The API requires at least one market header; keep the last selection.
      if (marketCodes.length === 0) {
        return context;
      }

      return { ...context, marketCodes };
    });
  }
}
