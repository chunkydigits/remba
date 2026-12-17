import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, Subject, catchError, of, switchMap, tap } from 'rxjs';
import { RouterLink } from '@angular/router';
import { PageTemplateComponent } from '../../../../components/page-template/page-template.component';
import { MaterialModule } from '../../../../core/material.module';
import { User } from '../../../../core/models/user.model';
import { UserService } from '../../../../core/services/user.service';

@Component({
  selector: 'app-account',
  imports: [AsyncPipe, ReactiveFormsModule, RouterLink, MaterialModule, PageTemplateComponent],
  templateUrl: './account.component.html',
  styleUrl: './account.component.scss',
})
export class AccountComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly userService = inject(UserService);

  readonly user$: Observable<User | null>;
  readonly bootstrapUser$: Observable<User | null>;
  saveError = '';
  saveSuccess = false;

  private readonly saveRequests = new Subject<void>();

  readonly socialPlatforms = [
    { value: 'youtube', label: 'YouTube' },
    { value: 'tiktok', label: 'TikTok' },
    { value: 'facebook', label: 'Facebook' },
    { value: 'instagram', label: 'Instagram' },
    { value: 'website', label: 'Website' },
  ];

  readonly form = this.formBuilder.nonNullable.group({
    displayName: ['', [Validators.required, Validators.maxLength(80)]],
    username: ['', [Validators.required, Validators.maxLength(40)]],
    bio: ['', [Validators.maxLength(500)]],
    visibility: ['private', Validators.required],
  });

  readonly socialProfiles: FormArray<FormGroup> = this.formBuilder.array<FormGroup>([]);

  readonly saveResult$: Observable<User | null> = this.saveRequests.pipe(
    switchMap(() => {
      if (this.form.invalid || this.socialProfiles.invalid) {
        this.form.markAllAsTouched();
        this.socialProfiles.markAllAsTouched();
        return of(null);
      }

      this.saveError = '';
      this.saveSuccess = false;
      const value = this.form.getRawValue();

      return this.userService
        .updateCurrentUser({
          displayName: value.displayName,
          username: value.username,
          profile: {
            bio: value.bio,
            visibility: value.visibility,
          },
          socialProfiles: this.socialProfiles.getRawValue().map((profile) => {
            const value = profile as { platform: string; url: string };
            return { platform: value.platform, url: value.url.trim() };
          }),
        })
        .pipe(
          tap(() => {
            this.saveSuccess = true;
          }),
          catchError((error) => {
            this.saveError = error?.error?.message || 'Unable to update your profile.';
            return of(null);
          }),
        );
    }),
  );

  constructor() {
    this.bootstrapUser$ = this.userService.loadCurrentUser();
    this.user$ = this.userService.currentUser$.pipe(
      tap((user) => {
        if (!user) {
          return;
        }

        this.form.patchValue({
          displayName: user.displayName,
          username: user.username,
          bio: user.profile.bio,
          visibility: user.profile.visibility || 'private',
        });
        this.socialProfiles.clear();
        for (const profile of user.socialProfiles || []) {
          this.socialProfiles.push(this.createSocialGroup(profile.platform, profile.url));
        }
      }),
    );
  }

  onSave(): void {
    this.saveRequests.next();
  }

  get socialProfileGroups(): FormGroup[] {
    return this.socialProfiles.controls;
  }

  addSocialProfile(): void {
    this.socialProfiles.push(this.createSocialGroup('website', ''));
  }

  removeSocialProfile(index: number): void {
    this.socialProfiles.removeAt(index);
  }

  private createSocialGroup(platform: string, url: string): FormGroup {
    return this.formBuilder.nonNullable.group({
      platform: [platform, Validators.required],
      url: [url, [Validators.required, Validators.maxLength(2048), Validators.pattern(/^https?:\/\/.+/)]],
    });
  }
}
