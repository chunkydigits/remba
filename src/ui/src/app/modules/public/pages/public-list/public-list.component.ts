import { AsyncPipe } from '@angular/common';
import { Component, OnDestroy, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import {
  Observable,
  Subject,
  catchError,
  combineLatest,
  filter,
  map,
  of,
  shareReplay,
  startWith,
  switchMap,
  take,
  tap,
} from 'rxjs';
import { ItemImageComponent } from '../../../../components/item-image/item-image.component';
import { PageTemplateComponent } from '../../../../components/page-template/page-template.component';
import { MaterialModule } from '../../../../core/material.module';
import { AuthUiService } from '../../../../core/services/auth-ui.service';
import { EntryService } from '../../../lists/services/entry.service';
import { ListService } from '../../../lists/services/list.service';
import { ListDetail, ListSummary } from '../../../lists/models/list.model';
import { PublicAttribute, PublicEntry, PublicList } from '../../models/public-catalog.model';
import { PublicCatalogService } from '../../services/public-catalog.service';

interface ListView {
  list: PublicList | null;
  error: string;
}

interface AddState {
  busy: boolean;
  message: string;
  error: boolean;
}

interface AddAction {
  entry: PublicEntry;
  listId: string;
  newListName: string;
  entityType?: string | null;
}

@Component({
  selector: 'app-public-list',
  imports: [AsyncPipe, ReactiveFormsModule, RouterLink, MaterialModule, PageTemplateComponent, ItemImageComponent],
  templateUrl: './public-list.component.html',
  styleUrl: './public-list.component.scss',
})
export class PublicListComponent implements OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly catalog = inject(PublicCatalogService);
  private readonly lists = inject(ListService);
  private readonly entries = inject(EntryService);
  private readonly authUi = inject(AuthUiService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly addActions = new Subject<AddAction>();
  private readonly copyActions = new Subject<PublicList>();

  readonly isAuthenticated$ = this.authUi.isAuthenticated$;
  readonly destinationForm = this.formBuilder.nonNullable.group({
    listId: [''],
    newListName: ['', [Validators.maxLength(120)]],
  });

  readonly view$: Observable<ListView> = this.route.paramMap.pipe(
    switchMap((params) => {
      const username = (params.get('username') || '').replace(/^@/, '');
      const listId = params.get('listId') || '';
      return this.catalog.getList(username, listId).pipe(
        map((list) => ({ list, error: '' })),
        catchError((error) =>
          of({
            list: null,
            error: error?.status === 404 ? '' : 'Unable to load this list.',
          }),
        ),
      );
    }),
    tap((view) => this.applyMeta(view.list)),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  readonly addingId$ = this.route.queryParamMap.pipe(
    map((params) => (params.get('add') || '').trim()),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  readonly ownLists$: Observable<ListSummary[]> = this.isAuthenticated$.pipe(
    switchMap((isAuthenticated) => (isAuthenticated ? this.lists.getOwnLists() : of([]))),
    catchError(() => of([])),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  readonly addState$: Observable<AddState> = this.addActions.pipe(
    switchMap((action) => this.performAdd(action)),
  );

  readonly copyState$: Observable<AddState> = this.copyActions.pipe(
    switchMap((list) => this.performCopy(list)),
    startWith({ busy: false, message: '', error: false }),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  readonly copyKickoff$ = combineLatest([
    this.view$,
    this.route.queryParamMap,
    this.isAuthenticated$,
  ]).pipe(
    filter(
      (state): state is [ListView & { list: PublicList }, ParamMap, boolean] =>
        state[2] && state[1].get('copy') === '1' && !!state[0].list,
    ),
    take(1),
    tap(([view]) => {
      this.copyActions.next(view.list);
      void this.router.navigate([], {
        queryParams: { copy: null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }),
    map(() => true),
  );

  ngOnDestroy(): void {
    this.applyMeta(null);
  }

  attributeValue(entry: PublicEntry, attribute: PublicAttribute): string {
    const value = entry.attributes?.[attribute.key];
    if (value === null || value === undefined || value === '') {
      return '';
    }

    return String(value);
  }

  startAdd(entry: PublicEntry, isAuthenticated: boolean): void {
    const target = this.router
      .createUrlTree([], {
        queryParams: { add: entry.entityId },
        queryParamsHandling: 'merge',
      })
      .toString();

    if (!isAuthenticated) {
      this.authUi.login(target);
      return;
    }

    void this.router.navigateByUrl(target);
  }

  cancelAdd(): void {
    void this.router.navigate([], {
      queryParams: { add: null },
      queryParamsHandling: 'merge',
    });
  }

  copyList(list: PublicList, isAuthenticated: boolean): void {
    if (!isAuthenticated) {
      const target = this.router
        .createUrlTree([], {
          queryParams: { copy: '1' },
          queryParamsHandling: 'merge',
        })
        .toString();
      this.authUi.login(target);
      return;
    }

    this.copyActions.next(list);
  }

  addToOwnList(entry: PublicEntry, entityType: string | null | undefined): void {
    const value = this.destinationForm.getRawValue();
    this.addActions.next({
      entry,
      listId: value.listId.trim(),
      newListName: value.newListName.trim(),
      entityType,
    });
  }

  private performCopy(list: PublicList): Observable<AddState> {
    return this.lists.copyPublic(list.ownerUsername, list.id).pipe(
      tap((created) => {
        void this.router.navigate(['/lists', created.id]);
      }),
      map(() => ({ busy: false, message: 'Copied to your lists.', error: false })),
      catchError((error) =>
        of({
          busy: false,
          message: error?.error?.message || 'Unable to copy this list.',
          error: true,
        }),
      ),
      startWith({ busy: true, message: 'Copying list…', error: false }),
    );
  }

  private performAdd(action: AddAction): Observable<AddState> {
    if (!action.listId && !action.newListName) {
      return of({ busy: false, message: 'Choose a list or name a new one.', error: true });
    }

    const destination$: Observable<ListDetail | null> = action.listId
      ? of(null)
      : this.lists.create({
          name: action.newListName,
          entityType: action.entry.entityType || action.entityType || undefined,
          entityTypes: (action.entry.entityType || action.entityType)
            ? [action.entry.entityType || action.entityType || '']
            : undefined,
          visibility: 'private',
        });

    return destination$.pipe(
      switchMap((created) =>
        this.entries.create(created?.id || action.listId, {
          name: action.entry.name,
          entityType: action.entry.entityType || action.entityType || undefined,
          entityId: action.entry.entityId || undefined,
          identifier:
            action.entry.identifierType && action.entry.identifierValue
              ? { type: action.entry.identifierType, value: action.entry.identifierValue }
              : undefined,
          imageUrl: action.entry.imageUrl || undefined,
          link: action.entry.link || undefined,
        }),
      ),
      map(() => ({ busy: false, message: 'Added to your list.', error: false })),
      catchError((error) =>
        of({
          busy: false,
          message: error?.error?.message || 'Unable to add this item.',
          error: true,
        }),
      ),
      startWith({ busy: true, message: '', error: false }),
    );
  }

  private applyMeta(list: PublicList | null): void {
    if (!list) {
      this.title.setTitle('Remba');
      this.meta.removeTag("property='og:title'");
      this.meta.removeTag("property='og:description'");
      this.meta.removeTag("property='og:url'");
      this.meta.removeTag("name='description'");
      return;
    }

    const description =
      list.description?.trim() || `A public list by ${list.ownerDisplayName} on Remba.`;
    const pageTitle = `${list.name} · @${list.ownerUsername}`;
    this.title.setTitle(`${pageTitle} · Remba`);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: pageTitle });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'article' });
    this.meta.updateTag({ property: 'og:url', content: window.location.href });
  }
}
