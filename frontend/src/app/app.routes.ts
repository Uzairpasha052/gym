import { Routes } from '@angular/router';
import { authGuard } from './guard/auth-guard/auth-guard';
import { sidebarPageGuard } from './guard/sidebar-page-guard/sidebar-page-guard';
import { AdminScreen } from './pages/assets/admin-screen/admin-screen/admin-screen';
import { NLogin } from './pages/n-login/n-login';

export const routes: Routes = [
  { path: '', component: NLogin },
  // Keep the attendance URL inside the AdminScreen layout below.

  // { path: 'extra', redirectTo: 'dashboard', pathMatch: 'full' },

  // Compatibility redirects for URLs that included the old /admin prefix.
  { path: 'admin', redirectTo: '/dashboard', pathMatch: 'full' },
  {
    path: 'admin',
    children: [
      { path: 'users', redirectTo: '/users', pathMatch: 'full' },
      { path: 'attendance', redirectTo: '/attendance', pathMatch: 'full' },
      { path: 'players', redirectTo: '/players', pathMatch: 'full' },
      { path: 'reports', redirectTo: '/reports', pathMatch: 'full' },
      { path: 'audit-logs', redirectTo: '/audit-logs', pathMatch: 'full' },
      { path: 'configuration', redirectTo: '/configuration', pathMatch: 'full' },
      { path: 'membership', redirectTo: '/membership', pathMatch: 'full' },
      { path: 'expiring-members', redirectTo: '/expiring-members', pathMatch: 'full' },
      { path: 'documents', redirectTo: '/documents', pathMatch: 'full'},
      {
        path: 'cash',
        children: [
          { path: 'in', redirectTo: '/cash/in', pathMatch: 'full' },
          { path: 'out', redirectTo: '/cash/out', pathMatch: 'full' }
        ]
      }
    ]
  },

  // Legacy dashboard entry points.
//   { path: 'take-attendance', redirectTo: 'homeScreen', pathMatch: 'full' },
  { path: 'adminScreen', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'cashScreen', redirectTo: 'cash/in', pathMatch: 'full' },

  {
    path: '',
    component: AdminScreen,
    canActivate: [authGuard],
    canActivateChild: [sidebarPageGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', loadComponent: () => import('./pages/dashboard/dashboard/dashboard').then(m => m.Dashboard) },
      { path: 'take-attendance', loadComponent: () => import('./pages/assets/home-screen/home-screen').then(m => m.HomeScreen) },
      { path: 'homeScreen', redirectTo: 'take-attendance', pathMatch: 'full' },
      { path: 'users', loadComponent: () => import('./pages/assets/users/users').then(m => m.Users) },
      { path: 'attendance', loadComponent: () => import('./pages/assets/attendance/attendance').then(m => m.AttendancePage) },
      { path: 'players', loadComponent: () => import('./pages/assets/playerRegister/player-register/player-register').then(m => m.PlayerRegister) },
      { path: 'reports', loadComponent: () => import('./pages/assets/reporting/reporting').then(m => m.Reporting) },
      { path: 'audit-logs', loadComponent: () => import('./pages/assets/audit-log/audit-log').then(m => m.AuditLog) },
      { path: 'configuration', loadComponent: () => import('./pages/assets/configuration/configuration').then(m => m.Configuration) },
      { path: 'membership', loadComponent: () => import('./pages/assets/membership/membership').then(m => m.Membership) },
      { path: 'expiring-members', loadComponent: () => import('./pages/assets/expiring-members/expiring-members').then(m => m.ExpiringMembers) },
      { path: 'documents', loadComponent: () => import('./pages/assets/documents/documents').then(m => m.Documents) },
      {
        path: 'cash',
        children: [
          { path: 'in', loadComponent: () => import('./pages/assets/cashIn/cash-in').then(m => m.CashIn) },
          { path: 'out', loadComponent: () => import('./pages/assets/cashOut/cash-out').then(m => m.CashOut) }
        ]
      }
    ]
  },

  { path: '**', redirectTo: 'dashboard' }
];
