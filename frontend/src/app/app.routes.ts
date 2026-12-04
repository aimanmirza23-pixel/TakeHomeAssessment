import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claimant' },
  {
    path: 'claimant',
    loadComponent: () =>
      import('./features/claimant/claimant.component').then((module) => module.ClaimantComponent),
  },
  { path: '**', redirectTo: 'claimant' },
];
