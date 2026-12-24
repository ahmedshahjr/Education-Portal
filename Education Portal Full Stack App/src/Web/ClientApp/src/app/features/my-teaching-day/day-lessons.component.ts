import { ChangeDetectionStrategy, Component, input, OnChanges, OnInit, signal, SimpleChanges } from '@angular/core';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { TimetableSlotDto } from '../../web-api-client';

/** One day's lessons as a list, with its loading, empty and error states. The page supplies the load. */
@Component({
  selector: 'app-day-lessons',
  imports: [EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './day-lessons.component.html',
  styleUrl: './day-lessons.component.css',
})
export class DayLessonsComponent implements OnInit, OnChanges {
  /** Loads the day's lessons. Called on start and again on Try again. */
  readonly source = input.required<() => Observable<TimetableSlotDto[]>>();

  /** Changing this key (the day or the campus filter) loads the lessons again. */
  readonly reloadKey = input<string>('');

  protected readonly lessons = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['reloadKey'] && !changes['reloadKey'].firstChange) {
      this.load();
    }
  }

  protected load(): void {
    this.loadError.set(null);
    this.lessons.set(null);
    this.source()().subscribe({
      next: (rows) => this.lessons.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The start or end time as HH:mm, from the server's time of day. */
  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
