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
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatCalendar, MatCalendarCellClassFunction, MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CalendarEventAudience,
  CalendarEventDto,
  CalendarEventType,
  CreateCalendarEventCommand,
  CreateHolidayCommand,
  HolidayAudience,
  HolidayDto,
  HolidayType,
  SchoolCalendarClient,
  SchoolEventDto,
  UpdateCalendarEventCommand,
  UpdateHolidayCommand,
} from '../../web-api-client';
import {
  eventAudienceOptions,
  eventTypeOptions,
  holidayAudienceOptions,
  holidayTypeOptions,
  labelOf,
} from './academic-calendar.labels';
import { coversDay, dateKey, fromApiDate, fromApiTime, isTimeRangeValid, monthRange, toApiTime } from './academic-calendar.logic';
import {
  endsOnOrAfterStartValidator,
  HOLIDAY_MAX_DAYS,
  spanUnderDaysValidator,
} from '../../shared/validation/date-validators';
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
  readonly holiday?: HolidayDto;
  readonly event?: CalendarEventDto;
  readonly schoolEvent?: SchoolEventDto;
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
    schoolEvent: event,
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
    holiday,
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
    event,
  };
}

/** An event's end time needs a start time and must come after it. */
function eventTimesValidator(group: AbstractControl): ValidationErrors | null {
  const start = group.get('startTime')?.value as string;
  const end = group.get('endTime')?.value as string;
  if (end && !start) {
    return { endNeedsStart: true };
  }
  return start && end && !isTimeRangeValid(start, end) ? { timeRange: true } : null;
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
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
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
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);

  /** The school's campuses, loaded once by the page. */
  readonly campuses = input.required<readonly CampusOption[]>();

  private readonly calendar = viewChild(MatCalendar<Date>);

  readonly selectedDay = signal<Date>(new Date(new Date().getFullYear(), new Date().getMonth(), new Date().getDate()));
  /** The first day of the month the calendar shows. */
  readonly month = signal<Date>(monthRange(new Date()).from);
  readonly campusId = signal<string | null>(null);

  /** Whether the school's own events (the Calendar feature's school events) are listed beside the holidays and events. */
  readonly showSchoolEvents = signal(true);

  readonly entries = signal<readonly CalendarEntry[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** The form that is open: a new or existing holiday or event, or null. */
  readonly editing = signal<{ kind: 'holiday' | 'event'; id: string | null } | null>(null);

  protected readonly holidayTypes = holidayTypeOptions();
  protected readonly holidayAudiences = holidayAudienceOptions();
  protected readonly eventTypes = eventTypeOptions();
  protected readonly eventAudiences = eventAudienceOptions();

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

  readonly holidayForm = this.formBuilder.group(
    {
      title: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
      campusId: this.formBuilder.nonNullable.control(''),
      startDate: this.formBuilder.control<Date | null>(null, Validators.required),
      endDate: this.formBuilder.control<Date | null>(null, Validators.required),
      type: this.formBuilder.nonNullable.control(HolidayType.Public),
      appliesTo: this.formBuilder.nonNullable.control(HolidayAudience.Both),
      isTentative: this.formBuilder.nonNullable.control(false),
    },
    {
      validators: [
        endsOnOrAfterStartValidator('startDate', 'endDate'),
        spanUnderDaysValidator('startDate', 'endDate', HOLIDAY_MAX_DAYS),
      ],
    }
  );

  readonly eventForm = this.formBuilder.group(
    {
      title: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
      description: this.formBuilder.nonNullable.control('', [Validators.maxLength(2000)]),
      campusId: this.formBuilder.nonNullable.control(''),
      eventDate: this.formBuilder.control<Date | null>(null, Validators.required),
      startTime: this.formBuilder.nonNullable.control(''),
      endTime: this.formBuilder.nonNullable.control(''),
      type: this.formBuilder.nonNullable.control(CalendarEventType.Other),
      audience: this.formBuilder.nonNullable.control(CalendarEventAudience.All),
    },
    { validators: [eventTimesValidator] }
  );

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

  startAddHoliday(): void {
    this.errors.set([]);
    const day = this.selectedDay();
    this.holidayForm.reset({
      title: '',
      campusId: this.campusId() ?? '',
      startDate: day,
      endDate: day,
      type: HolidayType.Public,
      appliesTo: HolidayAudience.Both,
      isTentative: false,
    });
    this.editing.set({ kind: 'holiday', id: null });
  }

  startAddEvent(): void {
    this.errors.set([]);
    this.eventForm.reset({
      title: '',
      description: '',
      campusId: this.campusId() ?? '',
      eventDate: this.selectedDay(),
      startTime: '',
      endTime: '',
      type: CalendarEventType.Other,
      audience: CalendarEventAudience.All,
    });
    this.editing.set({ kind: 'event', id: null });
  }

  startEdit(entry: CalendarEntry): void {
    // A school event is changed in the school calendar, not here.
    if (entry.kind === 'school') {
      return;
    }
    this.errors.set([]);
    if (entry.holiday) {
      const holiday = entry.holiday;
      this.holidayForm.reset({
        title: holiday.title,
        campusId: holiday.campusId ?? '',
        startDate: entry.startDate,
        endDate: entry.endDate,
        type: holiday.type,
        appliesTo: holiday.appliesTo,
        isTentative: holiday.isTentative,
      });
    } else if (entry.event) {
      const event = entry.event;
      this.eventForm.reset({
        title: event.title,
        description: event.description ?? '',
        campusId: event.campusId ?? '',
        eventDate: entry.startDate,
        startTime: fromApiTime(event.startTime),
        endTime: fromApiTime(event.endTime),
        type: event.type,
        audience: event.audience,
      });
    }
    this.editing.set({ kind: entry.kind, id: entry.id });
  }

  cancel(): void {
    this.errors.set([]);
    this.editing.set(null);
  }

  saveHoliday(): void {
    const value = this.holidayForm.getRawValue();
    const editing = this.editing();
    if (this.holidayForm.invalid || value.startDate === null || value.endDate === null || editing === null) {
      this.holidayForm.markAllAsTouched();
      return;
    }
    const body = {
      title: value.title.trim(),
      campusId: value.campusId || undefined,
      startDate: value.startDate,
      endDate: value.endDate,
      type: value.type,
      appliesTo: value.appliesTo,
      isTentative: value.isTentative,
    };
    const request: Observable<unknown> =
      editing.id === null
        ? this.client.createHoliday(undefined, new CreateHolidayCommand(body))
        : this.client.updateHoliday(undefined, editing.id, new UpdateHolidayCommand(body));
    this.run(request, $localize`:@@academicCalendar.holidaySaved:Holiday saved.`, () => this.editing.set(null));
  }

  saveEvent(): void {
    const value = this.eventForm.getRawValue();
    const editing = this.editing();
    if (this.eventForm.invalid || value.eventDate === null || editing === null) {
      this.eventForm.markAllAsTouched();
      return;
    }
    const body = {
      title: value.title.trim(),
      description: value.description.trim() || undefined,
      campusId: value.campusId || undefined,
      eventDate: value.eventDate,
      startTime: toApiTime(value.startTime),
      endTime: toApiTime(value.endTime),
      type: value.type,
      audience: value.audience,
    };
    const request: Observable<unknown> =
      editing.id === null
        ? this.client.createCalendarEvent(undefined, new CreateCalendarEventCommand(body))
        : this.client.updateCalendarEvent(undefined, editing.id, new UpdateCalendarEventCommand(body));
    this.run(request, $localize`:@@academicCalendar.eventSaved:Event saved.`, () => this.editing.set(null));
  }

  confirmDelete(entry: CalendarEntry): void {
    if (entry.kind === 'school') {
      return;
    }
    const data: ConfirmDialogData =
      entry.kind === 'holiday'
        ? {
            kind: 'delete',
            title: $localize`:@@academicCalendar.deleteHolidayTitle:Delete this holiday?`,
            item: entry.title,
            message: $localize`:@@academicCalendar.deleteHolidayMessage:The holiday is removed from the calendar.`,
            confirmLabel: $localize`:@@academicCalendar.delete:Delete`,
          }
        : {
            kind: 'delete',
            title: $localize`:@@academicCalendar.deleteEventTitle:Delete this event?`,
            item: entry.title,
            message: $localize`:@@academicCalendar.deleteEventMessage:The event is removed from the calendar.`,
            confirmLabel: $localize`:@@academicCalendar.delete:Delete`,
          };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed !== true) {
        return;
      }
      const request =
        entry.kind === 'holiday'
          ? this.client.deleteHoliday(undefined, entry.id)
          : this.client.deleteCalendarEvent(undefined, entry.id);
      this.run(request, $localize`:@@academicCalendar.entryDeleted:Removed from the calendar.`);
    });
  }

  private run(request: Observable<unknown>, done: string, after?: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        after?.();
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
