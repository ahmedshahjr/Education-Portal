import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { ClassLevel, EnquiryChannel, EnquiryOfficerDto, EnquiryStatus } from '../../web-api-client';
import { EnquiryFilters } from './enquiry-filters';
import { enquiryLevelLabel } from './enquiry-level-label';

/** The filters of the enquiries table; it says which to apply, all together (EDP-28). */
@Component({
  selector: 'app-enquiry-filters',
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-filters.component.html',
  styleUrl: './admissions.css',
})
export class EnquiryFiltersComponent {
  /** The staff the officer filter offers: those assigned to a campus the user may view (EDP-28). */
  readonly officers = input.required<readonly EnquiryOfficerDto[]>();
  readonly changed = output<EnquiryFilters>();

  /** The filters of the enquiries table (EDP-28). Every filter is optional, and the server applies them together. */
  protected readonly filterForm = inject(FormBuilder).nonNullable.group({
    level: ['' as ClassLevel | ''],
    status: ['' as EnquiryStatus | ''],
    channel: ['' as EnquiryChannel | ''],
    officer: [''],
    from: [''],
    to: [''],
  });
  /** The end of the submitted-date range is before its start. The server refuses it, so the form says so first. */
  protected readonly rangeInvalid = signal(false);
  protected readonly levels = Object.values(ClassLevel);
  protected readonly statuses = Object.values(EnquiryStatus);
  protected readonly channels = Object.values(EnquiryChannel);
  protected readonly levelLabel = enquiryLevelLabel;
  protected readonly toPickerDate = toPickerDate;

  protected chooseDate(control: FormControl<string>, date: Date | null): void {
    control.setValue(fromPickerDate(date));
    this.apply();
  }

  /** Passes the chosen filters on. A range that ends before it starts is refused here, as the server would. */
  protected apply(): void {
    const value = this.filterForm.getRawValue();
    const from = value.from ? new Date(value.from) : undefined;
    const to = value.to ? new Date(value.to) : undefined;
    this.rangeInvalid.set(!!from && !!to && to < from);
    if (this.rangeInvalid()) {
      return;
    }
    this.changed.emit({
      level: value.level || undefined,
      status: value.status || undefined,
      channel: value.channel || undefined,
      officer: value.officer || undefined,
      from,
      to,
    });
  }

  protected clearFilters(): void {
    this.filterForm.reset({ level: '', status: '', channel: '', officer: '', from: '', to: '' });
    this.apply();
  }
}
