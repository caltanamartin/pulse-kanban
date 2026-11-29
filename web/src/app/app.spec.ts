import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { NEVER } from 'rxjs';
import { routes } from './app.routes';
import { HealthPageComponent } from './health/health-page.component';
import { HealthService } from './health/health.service';

describe('App routes', () => {
  it('shows the health page on the root route', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        { provide: HealthService, useValue: { watch: () => NEVER } },
      ],
    });
    const harness = await RouterTestingHarness.create();

    const page = await harness.navigateByUrl('/', HealthPageComponent);

    expect(page).toBeInstanceOf(HealthPageComponent);
  });
});
