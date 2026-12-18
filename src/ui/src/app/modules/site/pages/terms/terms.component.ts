import { Component, OnDestroy, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { SiteLayoutComponent } from '../../components/site-layout/site-layout.component';
import { SITE_POLICY_UPDATED } from '../../site.constants';
import { clearSitePageMeta, setSitePageMeta } from '../../site-page-meta';

@Component({
  selector: 'app-terms',
  imports: [RouterLink, SiteLayoutComponent],
  templateUrl: './terms.component.html',
  styleUrl: './terms.component.scss',
})
export class TermsComponent implements OnDestroy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  readonly updated = SITE_POLICY_UPDATED;

  constructor() {
    setSitePageMeta(
      this.title,
      this.meta,
      'Terms',
      'The terms for using Remba, including anonymised list habits shared with third parties.',
    );
  }

  ngOnDestroy(): void {
    clearSitePageMeta(this.title, this.meta);
  }
}
