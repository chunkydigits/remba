import { Component, OnDestroy, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Meta, Title } from '@angular/platform-browser';
import { MaterialModule } from '../../../../core/material.module';
import { SiteLayoutComponent } from '../../components/site-layout/site-layout.component';
import { SITE_CONTACT_EMAIL } from '../../site.constants';
import { clearSitePageMeta, setSitePageMeta } from '../../site-page-meta';

@Component({
  selector: 'app-contact',
  imports: [ReactiveFormsModule, MaterialModule, SiteLayoutComponent],
  templateUrl: './contact.component.html',
  styleUrl: './contact.component.scss',
})
export class ContactComponent implements OnDestroy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly formBuilder = inject(FormBuilder);

  readonly contactEmail = SITE_CONTACT_EMAIL;
  mailOpened = false;

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(80)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(120)]],
    message: ['', [Validators.required, Validators.maxLength(4000)]],
  });

  constructor() {
    setSitePageMeta(
      this.title,
      this.meta,
      'Contact',
      'Contact Remba with questions, feedback, or a privacy request.',
    );
  }

  ngOnDestroy(): void {
    clearSitePageMeta(this.title, this.meta);
  }

  send(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const subject = `Remba message from ${value.name}`;
    const body = `${value.message}\n\nFrom: ${value.name}\nEmail: ${value.email}`;
    const href =
      `mailto:${this.contactEmail}` +
      `?subject=${encodeURIComponent(subject)}` +
      `&body=${encodeURIComponent(body)}`;

    this.mailOpened = true;
    window.location.href = href;
  }
}
