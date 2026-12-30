import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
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
import { endsOnOrAfterStartValidator, HOLIDAY_MAX_DAYS, spanUnderDaysValidator } from '../../shared/validation/date-validators';
import {
  CreateHolidayCommand,
  HolidayAudience,
  HolidayDto,
  HolidayType,
  SchoolCalendarDto,
  UpdateHolidayCommand,
} from '../../web-api-client';
import { holidayAudienceOptions, holidayTypeOptions } from './academic-calendar.labels';
import { fromApiDate } from './academic-calendar.logic';
import { CalendarEntryFormBase } from './calendar-entry-form.base';

/**
 * Adds or edits a holiday of the whole school or of one campus. Seven fields, so it is a page and not a dialog
 * (ADR-024).
 */
@Component({
  selector: 'app-holiday-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCheckboxModule,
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
  templateUrl: './holiday-form.page.html',
})
export class HolidayFormPage extends CalendarEntryFormBase<HolidayDto> {
  protected readonly kind = 'holiday';
  protected readonly heading = this.id
    ? $localize`:@@academicCalendar.editHolidayHeading:Edit holiday`
    : $localize`:@@academicCalendar.addHolidayHeading:Add a holiday`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@academicCalendar.pageTitle:Academic calendar`, route: '/academic-calendar' },
    { label: this.heading },
  ];
  protected readonly types = holidayTypeOptions();
  protected readonly audiences = holidayAudienceOptions();

  protected readonly form = this.formBuilder.group(
    {
      title: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
      /** Empty for the whole school. */
      campusId: this.formBuilder.nonNullable.control(this.campusFilter ?? ''),
      startDate: this.formBuilder.control<Date | null>(this.day, Validators.required),
      endDate: this.formBuilder.control<Date | null>(this.day, Validators.required),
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

  protected save(): void {
    const value = this.form.getRawValue();
    if (!this.ready() || value.startDate === null || value.endDate === null) {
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
    const request: Observable<unknown> = this.id
      ? this.client.updateHoliday(undefined, this.id, new UpdateHolidayCommand(body))
      : this.client.createHoliday(undefined, new CreateHolidayCommand(body));
    this.send(request, $localize`:@@academicCalendar.holidaySaved:Holiday saved.`, value.startDate);
  }

  protected entriesOf(month: SchoolCalendarDto): readonly HolidayDto[] {
    return month.holidays;
  }

  protected show(entry: HolidayDto): void {
    this.form.reset({
      title: entry.title,
      campusId: entry.campusId ?? '',
      startDate: fromApiDate(entry.startDate),
      endDate: fromApiDate(entry.endDate),
      type: entry.type,
      appliesTo: entry.appliesTo,
      isTentative: entry.isTentative,
    });
  }

  protected deleteRequest(id: string): Observable<unknown> {
    return this.client.deleteHoliday(undefined, id);
  }
}
