import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claimant' },
  {
    path: 'claimant',
    title: 'Claimant · APAC Claims',
    loadComponent: () =>
      import('./views/claimant/claimant').then((module) => module.ClaimantView),
  },
  {
    path: 'officer',
    title: 'Officer · APAC Claims',
    loadComponent: () => import('./views/officer/officer').then((module) => module.OfficerView),
  },
  {
    path: 'manager',
    title: 'Manager · APAC Claims',
    loadComponent: () => import('./views/manager/manager').then((module) => module.ManagerView),
  },
  { path: '**', redirectTo: 'claimant' },
];
