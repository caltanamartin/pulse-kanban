import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router, RouterOutlet } from '@angular/router';
import { SessionService } from './auth/session.service';
import { TopBarComponent } from './layout/top-bar.component';

@Component({
  imports: [
    MatButtonModule,
    MatCardModule,
    MatProgressSpinnerModule,
    RouterOutlet,
    TopBarComponent,
  ],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  protected readonly state = this.session.state;

  constructor() {
    void this.session.load();
  }

  protected async retry(): Promise<void> {
    const state = await this.session.retry();
    // The guard parked the person on the login page while the server was unreachable.
    if (state.kind === 'signed-in' && this.router.url.startsWith('/login')) {
      await this.router.navigateByUrl('/');
    }
  }
}
