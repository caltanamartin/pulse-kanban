import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';

@Component({
  selector: 'app-login-page',
  imports: [MatButtonModule, MatCardModule],
  templateUrl: './login-page.component.html',
  styles: `
    :host {
      display: flex;
      justify-content: center;
      padding: 16px;
    }

    mat-card {
      width: 100%;
      max-width: 400px;
    }
  `,
})
export class LoginPageComponent {
  /** The API comes back here with `?error=github` when the sign-in fails. */
  protected readonly failed = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((query) => query.has('error'))),
  );
}
