import { computed, effect, Injectable, signal } from '@angular/core';

export type Role = 'claimant' | 'officer' | 'manager';

export interface Persona {
  id: string;
  name: string;
  marketCode: string;
  subtitle: string;
}

export const CLAIMANTS: Persona[] = [
  {
    id: '11111111-1111-1111-1111-111111111001',
    name: 'Alice Tan',
    marketCode: 'SG',
    subtitle: 'Singapore · Motor and property',
  },
  {
    id: '22222222-2222-2222-2222-222222222002',
    name: 'Bob Lim',
    marketCode: 'TH',
    subtitle: 'Thailand · Motor and property',
  },
  {
    id: '66666666-6666-6666-6666-666666666006',
    name: 'Carol Wong',
    marketCode: 'SG',
    subtitle: 'Singapore · Property',
  },
  {
    id: '77777777-7777-7777-7777-777777777007',
    name: 'Nadia Ismail',
    marketCode: 'MY',
    subtitle: 'Malaysia · Motor and property',
  },
  {
    id: '88888888-8888-8888-8888-888888888008',
    name: 'Wai Lam',
    marketCode: 'HK',
    subtitle: 'Hong Kong · Motor and property',
  },
  {
    id: '99999999-9999-9999-9999-999999999009',
    name: 'Dewi Putri',
    marketCode: 'ID',
    subtitle: 'Indonesia · Motor and property',
  },
  {
    id: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
    name: 'Minh Tran',
    marketCode: 'VN',
    subtitle: 'Vietnam · Motor and property',
  },
];

export const OFFICERS: Persona[] = [
  {
    id: '33333333-3333-3333-3333-333333333003',
    name: 'Chen Wei',
    marketCode: 'SG',
    subtitle: 'Singapore · Claims officer',
  },
  {
    id: '44444444-4444-4444-4444-444444444004',
    name: 'Devi Nair',
    marketCode: 'TH',
    subtitle: 'Thailand · Claims officer',
  },
  {
    id: '77777777-7777-7777-7777-777777777107',
    name: 'Aisha Rahman',
    marketCode: 'MY',
    subtitle: 'Malaysia · Claims officer',
  },
  {
    id: '88888888-8888-8888-8888-888888888108',
    name: 'Maya Chan',
    marketCode: 'HK',
    subtitle: 'Hong Kong · Claims officer',
  },
  {
    id: '99999999-9999-9999-9999-999999999109',
    name: 'Agus Santoso',
    marketCode: 'ID',
    subtitle: 'Indonesia · Claims officer',
  },
  {
    id: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
    name: 'Linh Nguyen',
    marketCode: 'VN',
    subtitle: 'Vietnam · Claims officer',
  },
];

const STORAGE_KEY = 'apac-claims.session.v1';

interface StoredSelection {
  claimantId: string;
  officerId: string;
}

function loadSelection(): StoredSelection {
  const fallback: StoredSelection = { claimantId: CLAIMANTS[0].id, officerId: OFFICERS[0].id };

  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return fallback;
    }

    const parsed = JSON.parse(raw) as Partial<StoredSelection>;
    const claimantId = CLAIMANTS.some((persona) => persona.id === parsed.claimantId)
      ? parsed.claimantId!
      : fallback.claimantId;
    const officerId = OFFICERS.some((persona) => persona.id === parsed.officerId)
      ? parsed.officerId!
      : fallback.officerId;

    return { claimantId, officerId };
  } catch {
    return fallback;
  }
}

@Injectable({ providedIn: 'root' })
export class Session {
  private readonly selection = loadSelection();

  readonly role = signal<Role>('claimant');
  readonly claimantId = signal(this.selection.claimantId);
  readonly officerId = signal(this.selection.officerId);

  readonly currentClaimant = computed(
    () => CLAIMANTS.find((persona) => persona.id === this.claimantId()) ?? CLAIMANTS[0],
  );

  readonly currentOfficer = computed(
    () => OFFICERS.find((persona) => persona.id === this.officerId()) ?? OFFICERS[0],
  );

  constructor() {
    effect(() => {
      const selection: StoredSelection = {
        claimantId: this.claimantId(),
        officerId: this.officerId(),
      };

      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(selection));
      } catch {
        // Private browsing or storage disabled: selection still works for this tab.
      }
    });
  }
}
