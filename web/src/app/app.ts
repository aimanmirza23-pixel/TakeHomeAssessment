import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { CLAIMANTS, OFFICERS, Role, Session } from './core/session';

interface NavItem {
  path: string;
  label: string;
  role: Role;
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly claimants = CLAIMANTS;
  protected readonly officers = OFFICERS;

  protected readonly navItems: NavItem[] = [
    { path: '/claimant', label: 'Claimant', role: 'claimant' },
    { path: '/officer', label: 'Officer', role: 'officer' },
    { path: '/manager', label: 'Manager', role: 'manager' },
  ];

  constructor() {
    this.syncRole(this.router.url);

    this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe((event) => this.syncRole(event.urlAfterRedirects));
  }

  protected onClaimantChange(event: Event): void {
    this.session.claimantId.set((event.target as HTMLSelectElement).value);
  }

  protected onOfficerChange(event: Event): void {
    this.session.officerId.set((event.target as HTMLSelectElement).value);
  }

  private syncRole(url: string): void {
    if (url.startsWith('/officer')) {
      this.session.role.set('officer');
    } else if (url.startsWith('/manager')) {
      this.session.role.set('manager');
    } else {
      this.session.role.set('claimant');
    }
  }
}
