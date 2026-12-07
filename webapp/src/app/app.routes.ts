import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/transfers/transfers').then((m) => m.TransfersComponent),
  },
  { path: '**', redirectTo: '' },
];
