import { AsyncPipe } from '@angular/common';
import { Component, Input, OnChanges, inject } from '@angular/core';
import { map } from 'rxjs';
import { ThemeService } from '../../core/services/theme.service';

@Component({
  selector: 'app-item-image',
  imports: [AsyncPipe],
  templateUrl: './item-image.component.html',
  styleUrl: './item-image.component.scss',
})
export class ItemImageComponent implements OnChanges {
  private readonly theme = inject(ThemeService);

  @Input() src: string | null | undefined;
  @Input() alt = '';

  failed = false;

  readonly markSrc$ = this.theme.theme$.pipe(
    map((theme) =>
      theme === 'dark'
        ? 'assets/images/word-icon-transparent-dark.png'
        : 'assets/images/word-icon-transparent.png',
    ),
  );

  ngOnChanges(): void {
    this.failed = false;
  }

  onError(): void {
    this.failed = true;
  }
}
