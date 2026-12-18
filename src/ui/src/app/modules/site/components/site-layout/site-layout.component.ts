import { Component, Input } from '@angular/core';
import { PageTemplateComponent } from '../../../../components/page-template/page-template.component';

export type SiteArt = 'about' | 'contact' | 'privacy' | 'terms';

@Component({
  selector: 'app-site-layout',
  imports: [PageTemplateComponent],
  templateUrl: './site-layout.component.html',
  styleUrl: './site-layout.component.scss',
})
export class SiteLayoutComponent {
  @Input() title = '';
  @Input() lede = '';
  @Input() meta = '';
  @Input() art: SiteArt = 'about';
}
