import { AsyncPipe } from '@angular/common';
import { Component, OnDestroy, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Observable, catchError, map, of, shareReplay, switchMap, tap } from 'rxjs';
import { ItemImageComponent } from '../../../../components/item-image/item-image.component';
import { PageTemplateComponent } from '../../../../components/page-template/page-template.component';
import { MaterialModule } from '../../../../core/material.module';
import { PublicProfile } from '../../models/public-catalog.model';
import { PublicCatalogService } from '../../services/public-catalog.service';

interface ProfileView {
  profile: PublicProfile | null;
  error: string;
}

@Component({
  selector: 'app-public-profile',
  imports: [AsyncPipe, RouterLink, MaterialModule, PageTemplateComponent, ItemImageComponent],
  templateUrl: './public-profile.component.html',
  styleUrl: './public-profile.component.scss',
})
export class PublicProfileComponent implements OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly catalog = inject(PublicCatalogService);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  readonly view$: Observable<ProfileView> = this.route.paramMap.pipe(
    switchMap((params) => {
      const username = (params.get('username') || '').replace(/^@/, '');
      return this.catalog.getProfile(username).pipe(
        map((profile) => ({ profile, error: '' })),
        catchError((error) =>
          of({
            profile: null,
            error: error?.status === 404 ? '' : 'Unable to load this profile.',
          }),
        ),
      );
    }),
    tap((view) => this.applyMeta(view.profile)),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  ngOnDestroy(): void {
    this.applyMeta(null);
  }

  private applyMeta(profile: PublicProfile | null): void {
    if (!profile) {
      this.title.setTitle('Remba');
      this.meta.removeTag("property='og:title'");
      this.meta.removeTag("property='og:description'");
      this.meta.removeTag("property='og:url'");
      this.meta.removeTag("name='description'");
      return;
    }

    const description = profile.bio?.trim() || `Public lists by ${profile.displayName} on Remba.`;
    const pageTitle = `${profile.displayName} (@${profile.username}) · Remba`;
    this.title.setTitle(pageTitle);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: pageTitle });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'profile' });
    this.meta.updateTag({ property: 'og:url', content: window.location.href });
  }
}
