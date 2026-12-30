import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { priceValidator } from '../../shared/validation/money-validators';
import { CountryDto, CreatePriceBookCommand, PriceBookDto, PriceBooksClient, UpdatePriceBookCommand } from '../../web-api-client';

/** The highest tax rate, in percent (PriceBook.IsValidTaxRate, which also allows at most two decimals like a price). */
const MAX_TAX_RATE = 100;

export interface PriceBookDialogData {
  /** The price book to change; none adds one. */
  readonly book?: PriceBookDto;
  readonly countries: readonly CountryDto[];
}

/** Adds a country's price book, or changes its currency, tax rate and active switch. Closes with true after a save. */
@Component({
  selector: 'app-price-book-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatSlideToggleModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './price-book.dialog.html',
})
export class PriceBookDialog {
  private readonly client = inject(PriceBooksClient);
  private readonly toast = inject(ToastService);
  private readonly dialogRef = inject<MatDialogRef<PriceBookDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly data = inject<PriceBookDialogData>(MAT_DIALOG_DATA);
  protected readonly heading = this.data.book ? $localize`:@@pricing.editBookTitle:Edit price book` : $localize`:@@pricing.addBook:Add price book`;
  protected readonly hint = this.data.book?.countryCode ?? $localize`:@@form.requiredHint:Fields marked * are required.`;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  readonly form = inject(FormBuilder).nonNullable.group({
    countryCode: [this.data.book?.countryCode ?? '', [Validators.required]],
    currencyCode: [this.data.book?.currencyCode ?? '', [Validators.required, Validators.pattern(/^[A-Z]{3}$/)]],
    taxRate: [this.data.book?.taxRate ?? 0, [Validators.required, Validators.max(MAX_TAX_RATE), priceValidator]],
    isActive: [this.data.book?.isActive ?? true],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { countryCode, currencyCode, taxRate, isActive } = this.form.getRawValue();
    const book = this.data.book;
    const request: Observable<unknown> = book
      ? this.client.updatePriceBook(book.id, new UpdatePriceBookCommand({ id: book.id, currencyCode, taxRate, isActive }))
      : this.client.createPriceBook(new CreatePriceBookCommand({ countryCode, currencyCode }));

    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success(book ? $localize`:@@pricing.bookSaved:Price book saved.` : $localize`:@@pricing.bookAdded:Price book added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
