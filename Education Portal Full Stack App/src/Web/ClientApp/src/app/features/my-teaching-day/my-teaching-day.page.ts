import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ITimetableSlotDto, TimetableSlotDto, TimetableSlotsClient } from '../../web-api-client';
import { fromApiTime } from '../academic-calendar/academic-calendar.logic';

/** A lesson as the table shows it. */
interface TeachingLessonRow extends ITimetableSlotDto {
  readonly times: string;
  readonly roomLabel: string;
}

/** Today's date at UTC midnight, the form the API reads as the day asked for. */
export function todayAtUtcMidnight(now: Date = new Date()): Date {
  return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
}

/**
 * My Teaching Day (EDP-63, subtask 1): the lessons the signed-in teacher teaches today, from the timetable. The server returns
 * only the teacher's own courses and only the campuses the user can act on; this page shows what the server sends.
 */
@Component({
  selector: 'app-my-teaching-day-page',
  imports: [MatCardModule, PageHeaderComponent, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-teaching-day.page.html',
  styleUrl: '../academics/academics.css',
})
export class MyTeachingDayPage implements OnInit {
  private readonly client = inject(TimetableSlotsClient);

  /** The lessons of today, or null while they load. */
  protected readonly slots = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly TeachingLessonRow[]>(() =>
    (this.slots() ?? []).map((slot) => ({
      ...slot,
      times: `${fromApiTime(slot.start)}–${fromApiTime(slot.end)}`,
      roomLabel: slot.room ?? '',
    })),
  );

  protected readonly columns = signal<readonly DataTableColumn<TeachingLessonRow>[]>([
    { key: 'times', header: $localize`:@@myTeachingDay.colTime:Time`, valueFn: (r: TeachingLessonRow) => r.times },
    { key: 'courseName', header: $localize`:@@myTeachingDay.colCourse:Course`, valueFn: (r: TeachingLessonRow) => r.courseName },
    { key: 'roomLabel', header: $localize`:@@myTeachingDay.colRoom:Room`, valueFn: (r: TeachingLessonRow) => r.roomLabel },
  ]);

  ngOnInit(): void {
    this.client.getMyTeachingDay(todayAtUtcMidnight()).subscribe({
      next: (slots) => {
        this.slots.set(slots);
        this.loadError.set(null);
      },
      error: (error: unknown) => {
        this.slots.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }
}
