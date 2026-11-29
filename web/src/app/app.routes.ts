import { Routes } from '@angular/router';
import { LoginPageComponent } from './auth/login-page.component';
import { redirectIfSignedIn, requireSession } from './auth/session.guards';
import { HealthPageComponent } from './health/health-page.component';
import { HomePageComponent } from './home/home-page.component';

export const routes: Routes = [
  { path: '', component: HomePageComponent, canActivate: [requireSession] },
  { path: 'login', component: LoginPageComponent, canActivate: [redirectIfSignedIn] },
  { path: 'status', component: HealthPageComponent },
  { path: '**', redirectTo: '' },
];
