import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatCalendar, MatCalendarCellClassFunction, MatDatepickerModule } from '@angular/material/datepicker';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, CalendarEventDto, HolidayDto, ModuleCode, SchoolCalendarClient, SchoolEventDto } from '../../web-api-client';
import {
  deleteEntryQuestion,
  eventAudienceOptions,
  eventTypeOptions,
  holidayAudienceOptions,
  holidayTypeOptions,
  labelOf,
} from './academic-calendar.labels';
import { coversDay, dateKey, fromApiDate, fromApiTime, fromDateKey, monthRange } from './academic-calendar.logic';
import { SchoolCalendarApi } from './school-calendar.api';

/**
 * A holiday, a calendar event or a school event as the calendar shows it, with local calendar dates. A school event (from
 * the Calendar feature, for the whole school) is only read here: it is changed in the school calendar, not on this page.
 */
export interface CalendarEntry {
  readonly kind: 'holiday' | 'event' | 'school';
  readonly id: string;
  readonly title: string;
  readonly campusId: string | null;
  readonly startDate: Date;
  readonly endDate: Date;
  readonly typeLabel: string;
  readonly audienceLabel: string;
  readonly timeLabel: string;
  readonly isTentative: boolean;
}

/** The local calendar day of an instant, as a date at local midnight. */
function localDay(instant: Date): Date {
  return new Date(instant.getFullYear(), instant.getMonth(), instant.getDate());
}

/** A two-digit hour or minute. */
function twoDigits(value: number): string {
  return value.toString().padStart(2, '0');
}

function schoolEventEntry(event: SchoolEventDto): CalendarEntry {
  const starts = new Date(event.startsAt);
  const ends = new Date(event.endsAt);
  return {
    kind: 'school',
    id: event.id,
    title: event.title,
    campusId: null,
    startDate: localDay(starts),
    endDate: localDay(ends),
    typeLabel: $localize`:@@academicCalendar.schoolEvent:School event`,
    audienceLabel: '',
    timeLabel: `${twoDigits(starts.getHours())}:${twoDigits(starts.getMinutes())} – ${twoDigits(ends.getHours())}:${twoDigits(ends.getMinutes())}`,
    isTentative: false,
  };
}

function holidayEntry(holiday: HolidayDto): CalendarEntry {
  return {
    kind: 'holiday',
    id: holiday.id,
    title: holiday.title,
    campusId: holiday.campusId ?? null,
    startDate: fromApiDate(holiday.startDate),
    endDate: fromApiDate(holiday.endDate),
    typeLabel: labelOf(holidayTypeOptions(), holiday.type),
    audienceLabel: labelOf(holidayAudienceOptions(), holiday.appliesTo),
    timeLabel: '',
    isTentative: holiday.isTentative,
  };
}

function eventEntry(event: CalendarEventDto): CalendarEntry {
  const day = fromApiDate(event.eventDate);
  const start = fromApiTime(event.startTime);
  const end = fromApiTime(event.endTime);
  return {
    kind: 'event',
    id: event.id,
    title: event.title,
    campusId: event.campusId ?? null,
    startDate: day,
    endDate: day,
    typeLabel: labelOf(eventTypeOptions(), event.type),
    audienceLabel: labelOf(eventAudienceOptions(), event.audience),
    timeLabel: start === '' ? '' : end === '' ? start : `${start} – ${end}`,
    isTentative: false,
  };
}

/**
 * The school calendar: Angular Material's calendar (the theme has no calendar of its own, so it is drawn with the theme's
 * tokens) marks the days with a holiday or an event. Choosing a day lists what happens on it; the month's holidays and events
 * are listed beside it. A holiday or an event is for the whole school or for one campus.
 */
@Component({
  selector: 'app-school-calendar-panel',
  imports: [
    CalendarDatePipe,
    NgTemplateOutlet,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDatepickerModule,
    AppIconComponent,
    CampusFilterComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-calendar-panel.component.html',
  styleUrl: './academic-calendar.page.scss',
})
export class SchoolCalendarPanelComponent {
  private readonly api = inject(SchoolCalendarApi);
  private readonly client = inject(SchoolCalendarClient);
  private readonly rights = inject(RightsService);
  /** The day and the campus a link asks for, such as the way back from a form page. */
  private readonly link = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);

  /** What the user may do here; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Edit));
  protected readonly canDelete = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Delete));

  /** The school's campuses, loaded once by the page. */
  readonly campuses = input.required<readonly CampusOption[]>();

  private readonly calendar = viewChild(MatCalendar<Date>);

  readonly selectedDay = signal<Date>(fromDateKey(this.link.get('day')) ?? localDay(new Date()));
  /** The first day of the month the calendar shows. */
  readonly month = signal<Date>(monthRange(this.selectedDay()).from);
  readonly campusId = signal<string | null>(this.link.get('campusId'));

  /** Whether the school's own events (the Calendar feature's school events) are listed beside the holidays and events. */
  readonly showSchoolEvents = signal(true);

  readonly entries = signal<readonly CalendarEntry[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** What the add pages start with: the chosen day and the campus filter. */
  protected readonly addParams = computed(() => ({ day: dateKey(this.selectedDay()), campusId: this.campusId() }));

  /** What happens on the chosen day. */
  readonly dayEntries = computed(() => (this.entries() ?? []).filter((entry) => coversDay(entry.startDate, entry.endDate, this.selectedDay())));

  /** The calendar marks a day with a holiday, an event, or both. */
  protected readonly dateClass: MatCalendarCellClassFunction<Date> = (date, view) => {
    if (view !== 'month') {
      return '';
    }
    const onDay = (this.entries() ?? []).filter((entry) => coversDay(entry.startDate, entry.endDate, date));
    return {
      'mm-calendar-day--holiday': onDay.some((entry) => entry.kind === 'holiday'),
      'mm-calendar-day--event': onDay.some((entry) => entry.kind !== 'holiday'),
    };
  };

  constructor() {
    // Reload whenever the month or the campus changes.
    effect(() => this.load(this.month(), this.campusId(), this.showSchoolEvents()));

    // The calendar reports month changes (the arrows, the period picker) through its active date.
    afterNextRender(() => {
      const calendar = this.calendar();
      calendar?.stateChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        const shown = monthRange(calendar.activeDate).from;
        if (dateKey(shown) !== dateKey(this.month())) {
          this.month.set(shown);
        }
      });
    });
  }

  reload(): void {
    this.load(this.month(), this.campusId(), this.showSchoolEvents());
  }

  private load(month: Date, campusId: string | null, includeSchoolEvents: boolean): void {
    this.loadError.set(null);
    const { from, to } = monthRange(month);
    this.api.read(from, to, campusId, includeSchoolEvents).subscribe({
      next: (calendar) => {
        const entries = [
          ...calendar.holidays.map(holidayEntry),
          ...calendar.events.map(eventEntry),
          ...calendar.schoolEvents.map(schoolEventEntry),
        ].sort(
          (a, b) => dateKey(a.startDate).localeCompare(dateKey(b.startDate)) || a.title.localeCompare(b.title)
        );
        this.entries.set(entries);
        // The cells read their marks when drawn; draw them again with the new entries.
        this.calendar()?.updateTodaysDate();
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  setShowSchoolEvents(show: boolean): void {
    this.showSchoolEvents.set(show);
  }

  protected campusName(campusId: string | null): string {
    if (campusId === null) {
      return $localize`:@@academicCalendar.wholeSchool:Whole school`;
    }
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  selectDay(day: Date | null): void {
    if (day) {
      this.selectedDay.set(day);
    }
  }

  /** The page that edits an entry, and the day it finds the entry on. */
  protected editLink(entry: CalendarEntry): readonly string[] {
    return ['/academic-calendar', entry.kind === 'holiday' ? 'holidays' : 'events', entry.id, 'edit'];
  }

  protected editParams(entry: CalendarEntry): { day: string; campusId: string | null } {
    return { day: dateKey(entry.startDate), campusId: this.campusId() };
  }

  confirmDelete(entry: CalendarEntry): void {
    // A school event is changed in the school calendar, not here.
    if (entry.kind === 'school') {
      return;
    }
    this.confirmation.ask(deleteEntryQuestion(entry.kind, entry.title)).subscribe((confirmed) => {
      if (confirmed) {
        this.delete(entry);
      }
    });
  }

  private delete(entry: CalendarEntry): void {
    const request = entry.kind === 'holiday' ? this.client.deleteHoliday(undefined, entry.id) : this.client.deleteCalendarEvent(undefined, entry.id);
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@academicCalendar.entryDeleted:Removed from the calendar.`);
        this.reload();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected editEntryAria(name: string): string {
    return $localize`:@@academicCalendar.editEntry:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteEntryAria(name: string): string {
    return $localize`:@@academicCalendar.deleteEntry:Delete ${name}:INTERPOLATION:`;
  }
}
