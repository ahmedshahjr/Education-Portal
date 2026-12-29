import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { AssignmentsClient, HomeworkQueueItemDto } from '../../web-api-client';

/** The status a queue row is shown with. Ungraded work is listed first. */
export type HomeworkStatus = 'needsGrading' | 'graded' | 'open';

/** The status filter: every row, or one status. */
export type HomeworkFilter = 'all' | HomeworkStatus;

/**
 * The teacher's homework queue (EDP-18): the assignments of their own courses, with how many students handed in and how many are
 * still ungraded. The server orders the rows, and the status filter only narrows them.
 */
@Component({
  selector: 'app-my-homework-queue',
  imports: [MatTableModule, LocalDatePipe, LoadingStateComponent, MatCardModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-homework-queue.component.html',
  styleUrl: './my-homework-queue.component.css',
})
export class MyHomeworkQueueComponent implements OnInit {
  private readonly assignments = inject(AssignmentsClient);

  protected readonly items = signal<readonly HomeworkQueueItemDto[] | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly filter = signal<HomeworkFilter>('all');
  protected readonly visible = computed(() => {
    const rows = this.items() ?? [];
    const filter = this.filter();
    return filter === 'all' ? rows : rows.filter((row) => this.statusOf(row) === filter);
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.error.set(null);
    this.items.set(null);
    this.assignments.getMyQueue().subscribe({
      next: (rows) => this.items.set(rows),
      error: (error: unknown) => this.error.set(problemMessages(error)[0]),
    });
  }

  /** Ungraded work needs grading; work handed in and all graded is graded; anything else is open. */
  protected statusOf(row: HomeworkQueueItemDto): HomeworkStatus {
    if (row.ungraded > 0) {
      return 'needsGrading';
    }
    return row.submitted > 0 ? 'graded' : 'open';
  }

  protected statusLabel(status: HomeworkStatus): string {
    switch (status) {
      case 'needsGrading':
        return $localize`:@@myHomework.status.needsGrading:Needs grading`;
      case 'graded':
        return $localize`:@@myHomework.status.graded:Graded`;
      case 'open':
        return $localize`:@@myHomework.status.open:Open`;
    }
  }

}
