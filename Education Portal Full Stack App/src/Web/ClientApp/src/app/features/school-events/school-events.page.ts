import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { filter } from 'rxjs';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AccessRight, ModuleCode, SchoolEventDto, SchoolEventsClient } from '../../web-api-client';
import { SchoolEventFormDialog } from './school-event-form.dialog';
import { audienceLabel, fromDateInput, monthRange, toDateInput } from './school-events.logic';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/** An event as the table shows it. */
interface EventRow {
  readonly id: string;
  readonly title: string;
  readonly starts: string;
  readonly ends: string;
  readonly audience: string;
}

/**
 * The school's events (School module): what is on in a range of dates, and adding an event for everyone, staff, parents or
 * students. Times are shown in the user's time zone and stored in UTC.
 */
@Component({
  selector: 'app-school-events-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, DataTableComponent, PageHeaderComponent,
    CreateFabComponent,
    FilterBarComponent,],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-events.page.html',
  styleUrl: '../academics/academics.css',
})
export class SchoolEventsPage implements OnInit {
  protected readonly fabModule = ModuleCode.School;
  private readonly client = inject(SchoolEventsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  private readonly dates = new LocalDatePipe();

  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.School, AccessRight.Create));

  protected readonly events = signal<readonly SchoolEventDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly range = inject(FormBuilder).nonNullable.group({
    from: [toDateInput(monthRange(new Date()).from), Validators.required],
    to: [toDateInput(monthRange(new Date()).to), Validators.required],
  });

  protected readonly rows = computed<readonly EventRow[]>(() =>
    [...(this.events() ?? [])]
      .sort((a, b) => a.startsAt.getTime() - b.startsAt.getTime())
      .map((event) => ({
        id: event.id,
        title: event.title,
        starts: this.dates.transform(event.startsAt, 'dateTime'),
        ends: this.dates.transform(event.endsAt, 'dateTime'),
        audience: audienceLabel(event.audience),
      }))
  );

  protected readonly columns: DataTableColumn<EventRow>[] = [
    { key: 'title', header: $localize`:@@events.colTitle:Event`, valueFn: (e) => e.title },
    { key: 'starts', header: $localize`:@@events.colStarts:Starts`, valueFn: (e) => e.starts },
    { key: 'ends', header: $localize`:@@events.colEnds:Ends`, valueFn: (e) => e.ends },
    { key: 'audience', filter: true, header: $localize`:@@events.colAudience:For`, valueFn: (e) => e.audience },
  ];

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const from = fromDateInput(this.range.controls.from.value);
    const to = fromDateInput(this.range.controls.to.value);
    if (from === null || to === null || to < from) {
      this.loadError.set($localize`:@@events.rangeInvalid:Choose a start date and an end date that is not before it.`);
      return;
    }

    this.loadError.set(null);
    this.events.set(null);
    this.client.getCalendar(from, to).subscribe({
      next: (events) => this.events.set(events),
      error: (error: unknown) => {
        this.events.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  protected openForm(): void {
    this.dialog
      .open<SchoolEventFormDialog, unknown, boolean>(SchoolEventFormDialog, FORM_DIALOG)
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.load());
  }
}
