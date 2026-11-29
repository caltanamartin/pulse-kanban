import { TestBed } from '@angular/core/testing';
import { HomePageComponent } from './home-page.component';

describe('HomePageComponent', () => {
  it('says there are no boards yet', async () => {
    const fixture = TestBed.createComponent(HomePageComponent);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Todavía no tenés tableros',
    );
  });
});
