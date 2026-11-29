import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { LoginPageComponent } from './login-page.component';

describe('LoginPageComponent', () => {
  async function open(url: string) {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'login', component: LoginPageComponent }])],
    });
    const harness = await RouterTestingHarness.create(url);
    return { harness, page: harness.routeNativeElement! };
  }

  it('offers a full navigation to the API login', async () => {
    const { page } = await open('/login');

    const button = page.querySelector('a')!;
    expect(button.getAttribute('href')).toBe('/api/auth/login');
    expect(button.textContent!.trim()).toBe('Entrar con GitHub');
    expect(page.textContent).toContain('Pulse');
    expect(page.textContent).toContain('El tablero que se mueve con tu repo.');
    expect(page.textContent).not.toContain('No se pudo completar');
  });

  it('explains a failed sign-in', async () => {
    const { page } = await open('/login?error=github');

    expect(page.querySelector('[role="alert"]')!.textContent!.trim()).toBe(
      'No se pudo completar el ingreso con GitHub. Probá de nuevo.',
    );
  });

  it('drops the error when the query no longer carries it', async () => {
    const { harness } = await open('/login?error=github');

    await harness.navigateByUrl('/login');

    expect(harness.routeNativeElement!.querySelector('[role="alert"]')).toBeNull();
  });
});
