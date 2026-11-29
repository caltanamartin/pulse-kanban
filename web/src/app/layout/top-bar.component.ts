import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { SessionService } from '../auth/session.service';

@Component({
  selector: 'app-top-bar',
  imports: [MatButtonModule, MatToolbarModule],
  templateUrl: './top-bar.component.html',
  styles: `
    mat-toolbar {
      justify-content: flex-end;
      gap: 12px;
    }

    /* GitHub logins reach 39 characters: shorten them instead of pushing the button out. */
    span {
      min-width: 0;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    img,
    button {
      flex-shrink: 0;
    }
  `,
})
export class TopBarComponent {
  private readonly session = inject(SessionService);

  protected readonly user = computed(() => {
    const state = this.session.state();
    return state.kind === 'signed-in' ? state.user : undefined;
  });

  protected logout(): void {
    void this.session.logout();
  }
}
