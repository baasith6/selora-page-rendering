import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';
import { LayoutComponent } from './layout/layout.component';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login/login.component').then((m) => m.LoginComponent),
    canActivate: [guestGuard],
  },
  {
    path: '',
    component: LayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'shops',
        loadComponent: () =>
          import('./features/shops/shop-list/shop-list.component').then((m) => m.ShopListComponent),
      },
      {
        path: 'shops/new',
        loadComponent: () =>
          import('./features/shops/shop-create/shop-create.component').then((m) => m.ShopCreateComponent),
      },
      {
        path: 'shops/:id',
        loadComponent: () =>
          import('./features/shops/shop-detail/shop-detail.component').then((m) => m.ShopDetailComponent),
      },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
