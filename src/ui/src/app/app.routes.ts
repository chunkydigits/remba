import { Routes, UrlMatchResult, UrlSegment } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';

function publicProfileMatcher(segments: UrlSegment[]): UrlMatchResult | null {
  if (segments.length !== 1 || !segments[0].path.startsWith('@') || segments[0].path.length < 2) {
    return null;
  }

  return {
    consumed: segments,
    posParams: { username: new UrlSegment(segments[0].path.slice(1), {}) },
  };
}

function publicListMatcher(segments: UrlSegment[]): UrlMatchResult | null {
  if (segments.length !== 2 || !segments[0].path.startsWith('@') || segments[0].path.length < 2) {
    return null;
  }

  return {
    consumed: segments,
    posParams: {
      username: new UrlSegment(segments[0].path.slice(1), {}),
      listId: segments[1],
    },
  };
}

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () => import('./modules/home/home.routes').then((m) => m.HOME_ROUTES),
  },
  // Public site pages. No auth guard: these URLs must open without signing in.
  {
    path: 'about',
    loadComponent: () =>
      import('./modules/site/pages/about/about.component').then((m) => m.AboutComponent),
  },
  {
    path: 'contact',
    loadComponent: () =>
      import('./modules/site/pages/contact/contact.component').then((m) => m.ContactComponent),
  },
  {
    path: 'privacy',
    loadComponent: () =>
      import('./modules/site/pages/privacy/privacy.component').then((m) => m.PrivacyComponent),
  },
  {
    path: 'terms',
    loadComponent: () =>
      import('./modules/site/pages/terms/terms.component').then((m) => m.TermsComponent),
  },
  {
    path: 'account',
    canActivate: [authGuard],
    loadChildren: () => import('./modules/account/account.routes').then((m) => m.ACCOUNT_ROUTES),
  },
  {
    path: 'settings',
    canActivate: [authGuard],
    loadChildren: () => import('./modules/settings/settings.routes').then((m) => m.SETTINGS_ROUTES),
  },
  {
    path: 'lists',
    canActivate: [authGuard],
    loadChildren: () => import('./modules/lists/lists.routes').then((m) => m.LISTS_ROUTES),
  },
  {
    path: 'developer',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./modules/developer/pages/developer/developer.component').then(
        (m) => m.DeveloperComponent,
      ),
  },
  {
    path: 'save',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./modules/lists/pages/save-from-plugin/save-from-plugin.component').then(
        (m) => m.SaveFromPluginComponent,
      ),
  },
  {
    matcher: publicListMatcher,
    loadComponent: () =>
      import('./modules/public/pages/public-list/public-list.component').then(
        (m) => m.PublicListComponent,
      ),
  },
  {
    matcher: publicProfileMatcher,
    loadComponent: () =>
      import('./modules/public/pages/public-profile/public-profile.component').then(
        (m) => m.PublicProfileComponent,
      ),
  },
  {
    path: '**',
    redirectTo: '',
  },
];
