import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  CollectFeePaymentCommand,
  FeeInvoiceDto,
  FeeInvoicesClient,
  FeeReceiptsClient,
  PaymentMethod,
} from '../../web-api-client';
import { PAYMENT_REFERENCE_MAX_LENGTH, hasAtMostTwoDecimals, newIdempotencyKey, paymentMethodLabel } from './fee-counter.logic';

/**
 * Counter collection (EDP-42): takes a payment against an open invoice of a campus and shows the receipt number. The server
 * checks every rule again; the form mirrors the amount and reference limits first.
 */
@Component({
  selector: 'app-fee-counter-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './fee-counter.page.html',
  styleUrl: './fee-counter.page.css',
})
export class FeeCounterPage {
  private readonly invoicesClient = inject(FeeInvoicesClient);
  private readonly receipts = inject(FeeReceiptsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly invoices = signal<readonly FeeInvoiceDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly lastReceipt = signal<string | null>(null);

  /** Invoices that still owe money; a fully paid or voided one takes no payment. */
  readonly openInvoices = computed(() => (this.invoices() ?? []).filter((i) => i.balance > 0));

  /** One key per payment attempt, reused by a retry so the money is taken once. */
  private idempotencyKey = newIdempotencyKey();

  readonly form = this.formBuilder.nonNullable.group({
    invoiceId: ['', Validators.required],
    amount: [0, [Validators.required, Validators.min(0.01)]],
    method: [PaymentMethod.Cash as PaymentMethod, Validators.required],
    receivedOn: [null as Date | null, Validators.required],
    reference: ['', Validators.maxLength(PAYMENT_REFERENCE_MAX_LENGTH)],
  });

  protected readonly methodOptions = Object.values(PaymentMethod);
  protected readonly methodLabel = paymentMethodLabel;
  protected readonly maxReference = PAYMENT_REFERENCE_MAX_LENGTH;

  /** The invoice to choose once its list loads, when the page is opened from an invoice's Collect action (EDP-41). */
  private readonly presetInvoiceId = inject(ActivatedRoute).snapshot.queryParamMap.get('invoice');

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.invoices.set(null);
    this.lastReceipt.set(null);
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.invoicesClient.getFeeInvoices(campus, undefined, undefined, undefined, undefined).subscribe({
      next: (list) => {
        this.invoices.set(list);
        if (this.presetInvoiceId && list.some((i) => i.id === this.presetInvoiceId)) {
          this.form.patchValue({ invoiceId: this.presetInvoiceId });
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows the balance of the chosen invoice so the clerk sees how much is owed before typing the amount. */
  protected balanceOf(invoiceId: string): number {
    return this.invoices()?.find((i) => i.id === invoiceId)?.balance ?? 0;
  }

  collect(): void {
    const campus = this.campusId();
    const value = this.form.getRawValue();
    const amountOverBalance = !!value.invoiceId && value.amount > this.balanceOf(value.invoiceId);
    const badDecimals = !hasAtMostTwoDecimals(value.amount);
    if (campus === null || this.form.invalid || amountOverBalance || badDecimals) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.receipts
      .collectFeePayment(
        new CollectFeePaymentCommand({
          invoiceId: value.invoiceId,
          amount: value.amount,
          method: value.method,
          receivedOn: value.receivedOn!,
          reference: value.reference || undefined,
          idempotencyKey: this.idempotencyKey,
        }),
      )
      .subscribe({
        next: (receipt) => {
          this.saving.set(false);
          this.lastReceipt.set(receipt.number);
          this.idempotencyKey = newIdempotencyKey();
          this.form.patchValue({ invoiceId: '', amount: 0, reference: '' });
          this.toast.success($localize`:@@fees.counter.collected:The payment is recorded.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
