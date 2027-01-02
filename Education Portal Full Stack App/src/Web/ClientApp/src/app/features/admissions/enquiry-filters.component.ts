import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { EnquiryFilters } from './enquiry-filters';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/** The submitted-date range of the enquiries table (EDP-28). The other filters are on the column headers. */
@Component({
  selector: 'app-enquiry-filters',
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule,
    FilterBarComponent,],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-filters.component.html',
  styleUrl: './admissions.css',
})
export class EnquiryFiltersComponent {
  readonly changed = output<EnquiryFilters>();

  /** Both ends are optional, and the server applies them. */
  protected readonly filterForm = inject(FormBuilder).nonNullable.group({
    from: [''],
    to: [''],
  });
  /** The end of the submitted-date range is before its start. The server refuses it, so the form says so first. */
  protected readonly rangeInvalid = signal(false);
  protected readonly toPickerDate = toPickerDate;

  protected chooseDate(control: FormControl<string>, date: Date | null): void {
    control.setValue(fromPickerDate(date));
    this.apply();
  }

  /** Passes the chosen range on. A range that ends before it starts is refused here, as the server would. */
  protected apply(): void {
    const value = this.filterForm.getRawValue();
    const from = value.from ? new Date(value.from) : undefined;
    const to = value.to ? new Date(value.to) : undefined;
    this.rangeInvalid.set(!!from && !!to && to < from);
    if (this.rangeInvalid()) {
      return;
    }
    this.changed.emit({
      from,
      to,
    });
  }

  protected clearDates(): void {
    this.filterForm.reset({ from: '', to: '' });
    this.apply();
  }
}
