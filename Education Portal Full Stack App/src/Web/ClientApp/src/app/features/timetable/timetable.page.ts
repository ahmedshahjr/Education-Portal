import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ITimetableSlotDto,
  ModuleCode,
  TimetableSlotDto,
  TimetableSlotsClient,
} from '../../web-api-client';
import { fromApiTime } from '../academic-calendar/academic-calendar.logic';
import { compareLessons, weekdayLabel } from './timetable.logic';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/** A lesson as the table shows it. */
interface LessonRow extends ITimetableSlotDto {
  readonly dayName: string;
  readonly times: string;
  readonly campusName: string;
}

/**
 * The timetable (Timetable module): the lessons of each course by day and time. A lesson is added and changed on its
 * own page.
 */
@Component({
  selector: 'app-timetable-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    AppIconComponent,
    DataTableComponent,
    PageHeaderComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './timetable.page.html',
  styleUrl: '../academics/academics.css',
})
export class TimetablePage implements OnInit {
  protected readonly fabModule = ModuleCode.Timetable;
  private readonly client = inject(TimetableSlotsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);

  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Timetable, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Timetable, AccessRight.Edit));

  protected readonly slots = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly LessonRow[]>(() => {
    const campuses = new Map(this.campuses().map((campus) => [campus.id, campus.name]));
    return [...(this.slots() ?? [])]
      .sort((a, b) => compareLessons({ day: a.day, start: a.start }, { day: b.day, start: b.start }))
      .map((slot) => ({
        ...slot,
        dayName: weekdayLabel(slot.day),
        times: `${fromApiTime(slot.start)} - ${fromApiTime(slot.end)}`,
        campusName: slot.campusId ? (campuses.get(slot.campusId) ?? '') : $localize`:@@timetable.wholeSchool:Whole school`,
      }));
  });

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<LessonRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<LessonRow>[]>(() => [
    { key: 'day', filter: true, header: $localize`:@@timetable.colDay:Day`, valueFn: (l) => l.dayName },
    { key: 'times', header: $localize`:@@timetable.colTime:Time`, valueFn: (l) => l.times },
    { key: 'course', filter: true, header: $localize`:@@timetable.colCourse:Course`, valueFn: (l) => l.courseName },
    { key: 'campus', filter: true, header: $localize`:@@timetable.colCampus:Campus`, valueFn: (l) => l.campusName },
    { key: 'room', filter: true, header: $localize`:@@timetable.colRoom:Room`, valueFn: (l) => l.room ?? '' },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  ngOnInit(): void {
    this.campusesClient.getCampuses().subscribe({ next: (campuses) => this.campuses.set(campuses), error: () => this.campuses.set([]) });
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.client.getTimetableSlots(undefined).subscribe({
      next: (slots) => this.slots.set(slots),
      error: (error: unknown) => {
        this.slots.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected editAria(lesson: LessonRow): string {
    return $localize`:@@timetable.editOf:Edit ${lesson.courseName}:course:, ${lesson.dayName}:day: ${lesson.times}:times:`;
  }
}
