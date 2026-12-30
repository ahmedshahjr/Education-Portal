import { formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, inject, LOCALE_ID, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import {
  MAX_FEE_TAX_RATE,
  PHONE_PATTERN_MAX_LENGTH,
  phonePatternValidator,
  weekendDaysValidator,
} from '../../shared/validation/country-validators';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CountriesClient, CountryDto, DayOfWeek, UpdateCountryRegionalSettingsCommand } from '../../web-api-client';

/** The days of the week from Sunday, matching .NET's DayOfWeek (0 = Sunday). */
const DAYS: readonly DayOfWeek[] = [
  DayOfWeek.Sunday,
  DayOfWeek.Monday,
  DayOfWeek.Tuesday,
  DayOfWeek.Wednesday,
  DayOfWeek.Thursday,
  DayOfWeek.Friday,
  DayOfWeek.Saturday,
];

/**
 * A country's regional settings (master portal): how many decimals its currency shows, an optional pattern phone numbers
 * must match, the first day of the week and the weekend days. Schools of the country use them in their calendar.
 * Closes with true after a save.
 */
@Component({
  selector: 'app-country-regional-settings-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './country-regional-settings.dialog.html',
})
export class CountryRegionalSettingsDialog {
  private readonly client = inject(CountriesClient);
  private readonly toast = inject(ToastService);
  private readonly locale = inject(LOCALE_ID);

  private readonly dialogRef = inject<MatDialogRef<CountryRegionalSettingsDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly country = inject<CountryDto>(MAT_DIALOG_DATA);

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** Each day with its name in the page's language (2000-01-02 was a Sunday). */
  protected readonly days = DAYS.map((day, index) => ({
    value: day,
    label: formatDate(new Date(2000, 0, 2 + index), 'EEEE', this.locale),
  }));

  readonly form = inject(FormBuilder).nonNullable.group({
    currencyDecimals: [this.country.currencyDecimals, [Validators.required, Validators.min(0), Validators.max(4)]],
    feeTaxRate: [this.country.feeTaxRate, [Validators.required, Validators.min(0), Validators.max(MAX_FEE_TAX_RATE)]],
    phonePattern: [this.country.phonePattern ?? '', [Validators.maxLength(PHONE_PATTERN_MAX_LENGTH), phonePatternValidator]],
    weekStartDay: [this.country.weekStartDay, Validators.required],
    weekendDays: [[...this.country.weekendDays], [weekendDaysValidator]],
  });

  save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new UpdateCountryRegionalSettingsCommand({
      id: this.country.id,
      currencyDecimals: value.currencyDecimals,
      feeTaxRate: value.feeTaxRate,
      phonePattern: value.phonePattern.trim() || undefined,
      weekStartDay: value.weekStartDay,
      weekendDays: value.weekendDays,
    });
    this.busy.set(true);
    this.errors.set([]);
    this.client.updateCountryRegionalSettings(this.country.id, command).subscribe({
      next: () => {
        this.toast.success($localize`:@@countries.regionalSaved:Regional settings saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
