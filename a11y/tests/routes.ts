export type A11yRoute = { path: string; name: string };

/** Phase 0 public AAA routes (header-only chrome). */
export const phase0Public: A11yRoute[] = [
  { path: '/', name: 'home' },
  { path: '/login?tenant=oak', name: 'login' },
  { path: '/login/oidc/complete', name: 'oidc-complete' },
  { path: '/not-found', name: 'not-found' },
];

/** Phase 0 MIS records, settings, and role home. */
export const phase0Mis: A11yRoute[] = [
  { path: '/mis', name: 'app-home' },
  { path: '/mis/pupils', name: 'pupils' },
  { path: '/mis/pupils/new', name: 'pupil-new' },
  { path: '/mis/pupils/00000000-0000-0000-0000-000000000001', name: 'pupil-detail' },
  { path: '/mis/contacts', name: 'contacts' },
  { path: '/mis/staff', name: 'staff' },
  { path: '/mis/staff/00000000-0000-0000-0000-000000000001', name: 'staff-detail' },
  { path: '/mis/settings', name: 'settings' },
];

/** Phase 1 attendance and behaviour. */
export const phase1Routes: A11yRoute[] = [
  { path: '/mis/attendance', name: 'attendance' },
  { path: '/mis/attendance/trends', name: 'attendance-trends' },
  {
    path: '/mis/attendance/registers/00000000-0000-0000-0000-000000000001',
    name: 'register-detail',
  },
  { path: '/mis/behaviour', name: 'behaviour' },
  {
    path: '/mis/behaviour/00000000-0000-0000-0000-000000000001',
    name: 'incident-detail',
  },
];

/** Phase 2 meals, census/SWF, assessments, CTF/S2S. */
export const phase2Routes: A11yRoute[] = [
  { path: '/mis/meals', name: 'meals' },
  { path: '/mis/meals/reports', name: 'meal-reports' },
  {
    path: '/mis/meals/registers/00000000-0000-0000-0000-000000000001',
    name: 'meal-register-detail',
  },
  { path: '/mis/returns', name: 'returns' },
  {
    path: '/mis/returns/00000000-0000-0000-0000-000000000001',
    name: 'return-detail',
  },
  { path: '/mis/assessments', name: 'assessments' },
  { path: '/mis/transfers', name: 'transfers' },
];

/** Phase 3 reporting. */
export const phase3Routes: A11yRoute[] = [
  { path: '/mis/reports', name: 'reports' },
  { path: '/mis/reports/attendance', name: 'report-detail' },
];

/** Phase 4 PASS Tracker. */
export const phase4Routes: A11yRoute[] = [
  { path: '/mis/tracker', name: 'tracker' },
  { path: '/mis/tracker/all', name: 'tracker-class' },
];

/** Phase 5 secondary (analytics, progress, exams). */
export const phase5Routes: A11yRoute[] = [
  { path: '/mis/analytics', name: 'analytics' },
  { path: '/mis/progress', name: 'progress' },
  { path: '/mis/exams', name: 'exams' },
];

/** Phase 6 engagement (Communicate, Events, Observe, MAT). */
export const phase6Routes: A11yRoute[] = [
  { path: '/mis/communicate', name: 'communicate' },
  { path: '/mis/events', name: 'events' },
  { path: '/mis/observe', name: 'observe' },
  { path: '/mis/mat', name: 'mat-dashboard' },
];

/** Phase 7 appearance sample routes (light/dark). */
export const phase7ThemeRoutes: A11yRoute[] = [
  { path: '/', name: 'home' },
  { path: '/login?tenant=oak', name: 'login' },
  { path: '/mis', name: 'app-home' },
  { path: '/mis/pupils', name: 'pupils' },
  { path: '/mis/settings', name: 'settings' },
];

/** AA-floor pages (A11Y-01 remainder). */
export const aaFloorRoutes: A11yRoute[] = [
  { path: '/mis/settings/idp', name: 'idp-settings' },
  { path: '/Error', name: 'error' },
];
