import { ChangeDetectionStrategy, Component, effect, ElementRef, inject, input, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MarkSheetDetailDto, MarkSheetEventDto, MarkSheetsClient } from '../../web-api-client';
import { markSheetActionLabel } from './exam-labels';

/** Who sent, approved, sent back and reopened one mark sheet, and when (EDP-36 "History"). */
@Component({
  selector: 'app-mark-sheet-history',
  imports: [MatTableModule, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './mark-sheet-history.component.html',
  styleUrl: '../academics/academics.css',
})
export class MarkSheetHistoryComponent {
  private readonly client = inject(MarkSheetsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly fragment = inject(ActivatedRoute).snapshot.fragment;

  /** The sheet on screen. It is read again after every review step, and the history with it. */
  readonly sheet = input.required<MarkSheetDetailDto>();

  protected readonly events = signal<readonly MarkSheetEventDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly actionLabel = markSheetActionLabel;

  constructor() {
    effect((onCleanup) => {
      const request = this.client.getMarkSheetHistory(this.sheet().paperId).subscribe({
        next: (events) => {
          this.loadError.set(null);
          this.events.set(events);
          // The list's History action opens the sheet here.
          if (this.fragment === 'history') {
            this.host.nativeElement.scrollIntoView?.();
          }
        },
        error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
      });
      onCleanup(() => request.unsubscribe());
    });
  }
}
