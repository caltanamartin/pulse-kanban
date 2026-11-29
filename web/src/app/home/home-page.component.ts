import { Component } from '@angular/core';
import { MatCardModule } from '@angular/material/card';

@Component({
  selector: 'app-home-page',
  imports: [MatCardModule],
  templateUrl: './home-page.component.html',
  styles: `
    :host {
      display: block;
      padding: 16px;
    }
  `,
})
export class HomePageComponent {}
