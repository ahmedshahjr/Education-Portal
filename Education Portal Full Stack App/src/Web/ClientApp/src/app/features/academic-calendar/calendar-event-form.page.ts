import { ChangeDetectionStrategy, Component } from '@angular/core';
import { AbstractControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import {
  CalendarEventAudience,
  CalendarEventDto,
  CalendarEventType,
  CreateCalendarEventCommand,
  SchoolCalendarDto,
  UpdateCalendarEventCommand,
} from '../../web-api-client';
import { eventAudienceOptions, eventTypeOptions } from './academic-calendar.labels';
import { fromApiDate, fromApiTime, isTimeRangeValid, toApiTime } from './academic-calendar.logic';
import { CalendarEntryFormBase } from './calendar-entry-form.base';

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
 * Adds or edits a calendar event of the whole school or of one campus. Eight fields, so it is a page and not a dialog
 * (ADR-024).
 */
@Component({
  selector: 'app-calendar-event-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    AppIconComponent,
    FormPageComponent,
    FormSectionComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './calendar-event-form.page.html',
})
export class CalendarEventFormPage extends CalendarEntryFormBase<CalendarEventDto> {
  protected readonly kind = 'event';
  protected readonly heading = this.id
    ? $localize`:@@academicCalendar.editEventHeading:Edit event`
    : $localize`:@@academicCalendar.addEventHeading:Add an event`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@academicCalendar.pageTitle:Academic calendar`, route: '/academic-calendar' },
    { label: this.heading },
  ];
  protected readonly types = eventTypeOptions();
  protected readonly audiences = eventAudienceOptions();

  protected readonly form = this.formBuilder.group(
    {
      title: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
      description: this.formBuilder.nonNullable.control('', [Validators.maxLength(2000)]),
      /** Empty for the whole school. */
      campusId: this.formBuilder.nonNullable.control(this.campusFilter ?? ''),
      eventDate: this.formBuilder.control<Date | null>(this.day, Validators.required),
      startTime: this.formBuilder.nonNullable.control(''),
      endTime: this.formBuilder.nonNullable.control(''),
      type: this.formBuilder.nonNullable.control(CalendarEventType.Other),
      audience: this.formBuilder.nonNullable.control(CalendarEventAudience.All),
    },
    { validators: [eventTimesValidator] }
  );

  protected save(): void {
    const value = this.form.getRawValue();
    if (!this.ready() || value.eventDate === null) {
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
    const request: Observable<unknown> = this.id
      ? this.client.updateCalendarEvent(undefined, this.id, new UpdateCalendarEventCommand(body))
      : this.client.createCalendarEvent(undefined, new CreateCalendarEventCommand(body));
    this.send(request, $localize`:@@academicCalendar.eventSaved:Event saved.`, value.eventDate);
  }

  protected entriesOf(month: SchoolCalendarDto): readonly CalendarEventDto[] {
    return month.events;
  }

  protected show(entry: CalendarEventDto): void {
    this.form.reset({
      title: entry.title,
      campusId: entry.campusId ?? '',
      description: entry.description ?? '',
      eventDate: fromApiDate(entry.eventDate),
      startTime: fromApiTime(entry.startTime),
      endTime: fromApiTime(entry.endTime),
      type: entry.type,
      audience: entry.audience,
    });
  }

  protected deleteRequest(id: string): Observable<unknown> {
    return this.client.deleteCalendarEvent(undefined, id);
  }
}
