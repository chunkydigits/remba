import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { AuthService } from '@auth0/auth0-angular';
import { tap } from 'rxjs';
import { ThemeService } from './core/services/theme.service';
import { environment } from '../environments/environment';

@Component({
  selector: 'app-root',
  imports: [AsyncPipe, RouterOutlet],
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  // Ensure theme is applied as soon as the app boots.
  private readonly themeService = inject(ThemeService);

  readonly devFrame = environment.devFrame;

  readonly authRedirect$ = inject(AuthService).appState$.pipe(
    tap((state) => {
      const target = typeof state?.target === 'string' ? state.target : '';
      if (target.startsWith('/') && !target.startsWith('//')) {
        void inject(Router).navigateByUrl(target);
      }
    }),
  );
}
