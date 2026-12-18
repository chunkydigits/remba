import { Component, OnDestroy, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { SiteLayoutComponent } from '../../components/site-layout/site-layout.component';
import { SITE_CONTACT_EMAIL, SITE_POLICY_UPDATED } from '../../site.constants';
import { clearSitePageMeta, setSitePageMeta } from '../../site-page-meta';

@Component({
  selector: 'app-privacy',
  imports: [RouterLink, SiteLayoutComponent],
  templateUrl: './privacy.component.html',
  styleUrl: './privacy.component.scss',
})
export class PrivacyComponent implements OnDestroy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  readonly contactEmail = SITE_CONTACT_EMAIL;
  readonly updated = SITE_POLICY_UPDATED;

  constructor() {
    setSitePageMeta(
      this.title,
      this.meta,
      'Privacy',
      'How Remba collects information, and how anonymised list habits may be used to advise third parties.',
    );
  }

  ngOnDestroy(): void {
    clearSitePageMeta(this.title, this.meta);
  }
}
