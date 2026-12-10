import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { StudentOpenings } from './pages/student/student-openings/student-openings';
import { MyApplications } from './pages/student/my-applications/my-applications';
import { StudentProfilePage } from './pages/student/profile/profile';
import { OpeningDetails } from './pages/student/opening-details/opening-details';
import { AdminOpenings } from './pages/admin/admin-openings/admin-openings';
import { Applicants } from './pages/admin/applicants/applicants';
import { StudentOffers } from './pages/student/offers/offers';
import { StudentAnnouncements } from './pages/student/announcements/announcements';
import { AdminAnnouncements } from './pages/admin/announcements/announcements';
import { AnalyticsPage } from './pages/admin/analytics/analytics';
import { AdminStudents } from './pages/admin/students/students';
import { ForgotPassword } from './pages/forgot-password/forgot-password';
import { ResetPassword } from './pages/reset-password/reset-password';
import { roleGuard } from './core/role.guard';

export const routes: Routes = [
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: 'forgot-password', component: ForgotPassword },
  { path: 'reset-password', component: ResetPassword },
  { path: 'student', component: StudentOpenings, canActivate: [roleGuard('Student')] },
  { path: 'student/openings/:id', component: OpeningDetails, canActivate: [roleGuard('Student')] },
  { path: 'student/applications', component: MyApplications, canActivate: [roleGuard('Student')] },
  { path: 'student/offers', component: StudentOffers, canActivate: [roleGuard('Student')] },
  { path: 'student/announcements', component: StudentAnnouncements, canActivate: [roleGuard('Student')] },
  { path: 'student/profile', component: StudentProfilePage, canActivate: [roleGuard('Student')] },
  { path: 'admin', component: AdminOpenings, canActivate: [roleGuard('Admin')] },
  { path: 'admin/analytics', component: AnalyticsPage, canActivate: [roleGuard('Admin')] },
  { path: 'admin/students', component: AdminStudents, canActivate: [roleGuard('Admin')] },
  { path: 'admin/announcements', component: AdminAnnouncements, canActivate: [roleGuard('Admin')] },
  { path: 'admin/openings/:id/applicants', component: Applicants, canActivate: [roleGuard('Admin')] },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', redirectTo: 'login' }
];
