import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SessionService, SessionState } from '../auth/session.service';
import { TopBarComponent } from './top-bar.component';

describe('TopBarComponent', () => {
  async function render() {
    const logout = vi.fn().mockResolvedValue(undefined);
    const state = signal<SessionState>({
      kind: 'signed-in',
      user: { id: '1', login: 'octocat', name: null, avatarUrl: 'https://a/1.png' },
    });
    TestBed.configureTestingModule({
      providers: [{ provide: SessionService, useValue: { state, logout } }],
    });
    const fixture = TestBed.createComponent(TopBarComponent);
    await fixture.whenStable();
    return { bar: fixture.nativeElement as HTMLElement, logout };
  }

  it('shows the login and the avatar', async () => {
    const { bar } = await render();

    const avatar = bar.querySelector('img')!;
    expect(avatar.getAttribute('src')).toBe('https://a/1.png');
    expect(avatar.getAttribute('alt')).toBe('octocat');
    expect(avatar.getAttribute('width')).toBe('32');
    expect(avatar.getAttribute('height')).toBe('32');
    expect(bar.textContent).toContain('octocat');
  });

  it('Salir signs out', async () => {
    const { bar, logout } = await render();

    const button = bar.querySelector('button')!;
    expect(button.textContent!.trim()).toBe('Salir');
    button.click();

    expect(logout).toHaveBeenCalledOnce();
  });
});
