import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claimant' },
  {
    path: 'claimant',
    loadComponent: () =>
      import('./features/claimant/claimant.component').then((module) => module.ClaimantComponent),
  },
  {
    path: 'officer',
    loadComponent: () =>
      import('./features/officer/officer.component').then((module) => module.OfficerComponent),
  },
  { path: '**', redirectTo: 'claimant' },
];
