import { formatDate } from '@angular/common';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { NEVER } from 'rxjs';
import { appConfig } from './app.config';
import { routes } from './app.routes';
import { HealthPageComponent } from './health/health-page.component';
import { HealthService } from './health/health.service';

describe('App routes', () => {
  it('routes /status to the health page', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        { provide: HealthService, useValue: { watch: () => NEVER } },
      ],
    });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/status', HealthPageComponent);

    expect(harness.routeNativeElement?.tagName.toLowerCase()).toBe('app-health-page');
  });
});

describe('App config', () => {
  it('uses the Spanish locale', () => {
    TestBed.configureTestingModule({ providers: appConfig.providers });

    const locale = TestBed.inject(LOCALE_ID);

    expect(locale).toBe('es');
    expect(formatDate(new Date(2026, 10, 29), 'MMMM', locale)).toBe('noviembre');
  });
});
