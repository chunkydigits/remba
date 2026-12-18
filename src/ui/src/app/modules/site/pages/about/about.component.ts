import { Component, OnDestroy, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { SiteLayoutComponent } from '../../components/site-layout/site-layout.component';
import { clearSitePageMeta, setSitePageMeta } from '../../site-page-meta';

@Component({
  selector: 'app-about',
  imports: [SiteLayoutComponent],
  templateUrl: './about.component.html',
  styleUrl: './about.component.scss',
})
export class AboutComponent implements OnDestroy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);

  constructor() {
    setSitePageMeta(
      this.title,
      this.meta,
      'About',
      'Remba is a place to create, organise and share lists of the things you care about.',
    );
  }

  ngOnDestroy(): void {
    clearSitePageMeta(this.title, this.meta);
  }
}
