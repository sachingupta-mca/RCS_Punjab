import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { RegistrationFormComponent } from './pages/registration-form/registration-form.component';
import { ProfileComponent } from './pages/profile/profile.component';
import { authGuard, redirectIfAuthenticatedGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'login', component: LoginComponent, canActivate: [redirectIfAuthenticatedGuard] },
  { path: 'register', component: RegisterComponent, canActivate: [redirectIfAuthenticatedGuard] },
  { path: 'applicant/dashboard', component: DashboardComponent, canActivate: [authGuard] },
  { path: 'applicant/profile', component: ProfileComponent, canActivate: [authGuard] },
  { path: 'applicant/registration/new', component: RegistrationFormComponent, canActivate: [authGuard] },
  { path: '**', redirectTo: '' }
];
