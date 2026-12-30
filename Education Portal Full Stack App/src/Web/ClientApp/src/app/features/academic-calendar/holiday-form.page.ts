import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { endsOnOrAfterStartValidator, HOLIDAY_MAX_DAYS, spanUnderDaysValidator } from '../../shared/validation/date-validators';
import {
  AccessRight,
  CampusesClient,
  CreateHolidayCommand,
  HolidayAudience,
  HolidayDto,
  HolidayType,
  ModuleCode,
  SchoolCalendarClient,
  UpdateHolidayCommand,
} from '../../web-api-client';
import { deleteEntryQuestion, holidayAudienceOptions, holidayTypeOptions } from './academic-calendar.labels';
import { dateKey, fromApiDate, fromDateKey, monthRange } from './academic-calendar.logic';
import { SchoolCalendarApi } from './school-calendar.api';

/**
 * Adds or edits a holiday of the whole school or of one campus. Seven fields, so it is a page and not a dialog
 * (ADR-024). The address names the day, because the API reads the calendar by month and has no read of one entry.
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
export class HolidayFormPage implements HasUnsavedChanges {
  private readonly api = inject(SchoolCalendarApi);
  private readonly client = inject(SchoolCalendarClient);
  private readonly rights = inject(RightsService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly route = inject(ActivatedRoute).snapshot;

  /** The holiday to edit, or null to add one. */
  protected readonly id = this.route.paramMap.get('holidayId');
  /** The day and the campus filter of the calendar the page was opened from. */
  private readonly day = fromDateKey(this.route.queryParamMap.get('day')) ?? new Date();
  private readonly campusFilter = this.route.queryParamMap.get('campusId');

  protected readonly heading = this.id
    ? $localize`:@@academicCalendar.editHolidayHeading:Edit holiday`
    : $localize`:@@academicCalendar.addHolidayHeading:Add a holiday`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@academicCalendar.pageTitle:Academic calendar`, route: '/academic-calendar' },
    { label: this.heading },
  ];
  protected readonly types = holidayTypeOptions();
  protected readonly audiences = holidayAudienceOptions();
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly entry = signal<HolidayDto | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly canDelete = computed(() => this.entry() !== null && this.rights.can(ModuleCode.AcademicSetup, AccessRight.Delete));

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

  constructor() {
    // Without the campus list the entry can still be for the whole school, as on the calendar.
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (campuses) => this.campuses.set(campuses.map((campus) => ({ id: campus.id, name: campus.name }))),
        error: () => this.campuses.set([]),
      });
    if (this.id) {
      this.load(this.id);
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** Back to the calendar, on the day of the entry. */
  protected back(day: Date = this.day): void {
    void this.router.navigate(['/academic-calendar'], { queryParams: { day: dateKey(day), campusId: this.campusFilter } });
  }

  protected save(): void {
    const value = this.form.getRawValue();
    if (this.busy() || (this.id !== null && this.entry() === null) || !readyToSave(this.form, this.host) || value.startDate === null || value.endDate === null) {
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

  protected confirmDelete(entry: HolidayDto): void {
    this.confirmation.ask(deleteEntryQuestion('holiday', entry.title)).subscribe((confirmed) => {
      if (confirmed) {
        this.send(this.client.deleteHoliday(undefined, entry.id), $localize`:@@academicCalendar.entryDeleted:Removed from the calendar.`, this.day);
      }
    });
  }

  private send(request: Observable<unknown>, done: string, day: Date): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(done);
        this.back(day);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private load(id: string): void {
    const { from, to } = monthRange(this.day);
    this.api.read(from, to, this.campusFilter, false).subscribe({
      next: ({ holidays }) => {
        const entry = holidays.find((item) => item.id === id);
        if (!entry) {
          this.errors.set([$localize`:@@academicCalendar.entryNotFound:This entry was not found. It may have been removed or moved to another month.`]);
          return;
        }
        this.entry.set(entry);
        this.form.reset({
          title: entry.title,
          campusId: entry.campusId ?? '',
          startDate: fromApiDate(entry.startDate),
          endDate: fromApiDate(entry.endDate),
          type: entry.type,
          appliesTo: entry.appliesTo,
          isTentative: entry.isTentative,
        });
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }
}
