import { Meta, Title } from '@angular/platform-browser';

export function setSitePageMeta(
  title: Title,
  meta: Meta,
  page: string,
  description: string,
): void {
  const pageTitle = `${page} · Remba`;
  title.setTitle(pageTitle);
  meta.updateTag({ name: 'description', content: description });
  meta.updateTag({ property: 'og:title', content: pageTitle });
  meta.updateTag({ property: 'og:description', content: description });
  meta.updateTag({ property: 'og:type', content: 'website' });
  meta.updateTag({ property: 'og:url', content: window.location.href });
}

export function clearSitePageMeta(title: Title, meta: Meta): void {
  title.setTitle('Remba');
  meta.removeTag("name='description'");
  meta.removeTag("property='og:title'");
  meta.removeTag("property='og:description'");
  meta.removeTag("property='og:url'");
  meta.removeTag("property='og:type'");
}
