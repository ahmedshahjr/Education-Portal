import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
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
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { DOCUMENT } from '@angular/common';
import { saveFile } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  FeeReceiptDto,
  FeeReceiptsClient,
  PaymentMethod,
  ReverseFeeReceiptCommand,
} from '../../web-api-client';
import { RECEIPT_SECTION_MAX_LENGTH, REVERSAL_REASON_MAX_LENGTH, utcDayStart } from './fee-receipts.logic';
import { paymentMethodLabel } from './fee-counter.logic';

/**
 * Counter receipts of a campus (EDP-42): the receipts taken, which were reversed, and a form that reverses one with a reason.
 * The server decides who may reverse (the Approve right, and never the collector); the form only mirrors the reason limit.
 */
@Component({
  selector: 'app-fee-receipts-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './fee-receipts.page.html',
  styleUrl: './fee-receipts.page.css',
})
export class FeeReceiptsPage {
  private readonly receiptsClient = inject(FeeReceiptsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly document = inject(DOCUMENT);

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeReceiptDto>>>('actionsCell');
  private readonly formDirective = viewChild(FormGroupDirective);
  private readonly reasonInput = viewChild<ElementRef<HTMLInputElement>>('reasonInput');

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly rows = signal<readonly FeeReceiptDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  protected readonly columns = computed<DataTableColumn<FeeReceiptDto>[]>(() => [
    { key: 'number', header: $localize`:@@fees.receipts.number:Receipt`, valueFn: (r) => r.number, sortable: true },
    { key: 'invoice', header: $localize`:@@fees.receipts.invoice:Invoice`, valueFn: (r) => r.invoiceNumber },
    { key: 'amount', header: $localize`:@@fees.receipts.amount:Amount`, valueFn: (r) => String(r.amount), sortable: true },
    { key: 'method', header: $localize`:@@fees.receipts.method:Method`, valueFn: (r) => paymentMethodLabel(r.method) },
    { key: 'date', header: $localize`:@@fees.receipts.date:Received on`, valueFn: (r) => r.receivedOn.toISOString().slice(0, 10), sortable: true },
    { key: 'status', header: $localize`:@@fees.receipts.status:Status`, valueFn: (r) => (r.reversed ? $localize`:@@fees.receipts.reversed:Reversed` : $localize`:@@fees.receipts.active:Active`) },
    { key: 'student', header: $localize`:@@fees.receipts.student:Student`, valueFn: (r) => r.studentName ?? '', sortable: true },
    { key: 'section', header: $localize`:@@fees.receipts.section:Section`, valueFn: (r) => r.section ?? '', sortable: true },
    { key: 'collectedBy', header: $localize`:@@fees.receipts.collectedBy:Collected by`, valueFn: (r) => r.collectedBy ?? '' },
    { key: 'actions', header: $localize`:@@fees.receipts.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  /** Downloads the receipt as a PDF (EDP-42). */
  printReceipt(receipt: FeeReceiptDto): void {
    this.receiptsClient.getFeeReceiptPdf(receipt.id).subscribe({
      next: (file) => saveFile(this.document, file.data, `${receipt.number}.pdf`),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Starts the reversal of a row's receipt: picks it in the form below and moves to the reason. */
  chooseForReversal(receipt: FeeReceiptDto): void {
    this.form.controls.receiptId.setValue(receipt.id);
    this.reasonInput()?.nativeElement.focus();
  }

  /** The reversal form. The reason is required and at most the server's limit. */
  readonly form = this.formBuilder.nonNullable.group({
    receiptId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(REVERSAL_REASON_MAX_LENGTH)]],
  });

  protected readonly maxReason = REVERSAL_REASON_MAX_LENGTH;

  /** The filters: the days received, the payment mode and the section. The server applies them, so the list reloads. */
  readonly fromDate = this.formBuilder.control<Date | null>(null);
  readonly toDate = this.formBuilder.control<Date | null>(null);
  protected readonly methodFilter = signal<PaymentMethod | null>(null);
  protected readonly paymentMethods = Object.values(PaymentMethod);
  readonly sectionFilter = this.formBuilder.nonNullable.control('', Validators.maxLength(RECEIPT_SECTION_MAX_LENGTH));
  protected readonly sectionName = signal<string | null>(null);
  protected readonly maxSectionFilter = RECEIPT_SECTION_MAX_LENGTH;

  protected methodLabel(method: PaymentMethod): string {
    return paymentMethodLabel(method);
  }

  /** Filters by payment mode. */
  selectMethod(method: PaymentMethod | null): void {
    this.methodFilter.set(method);
    this.load();
  }

  /** Applies the chosen days, from and to, inclusive. */
  selectDates(): void {
    this.load();
  }

  /** Filters by section once the typed name is within the limit (empty shows every section). */
  selectSection(): void {
    if (this.sectionFilter.invalid) {
      this.sectionFilter.markAsTouched();
      return;
    }
    const value = this.sectionFilter.value.trim();
    this.sectionName.set(value === '' ? null : value);
    this.load();
  }

  /** Receipts that can still be reversed. */
  readonly reversible = () => (this.rows() ?? []).filter((r) => !r.reversed);

  constructor() {
    // A dashboard drill-down names the campus to show; the server still checks it on every request.
    const requested = this.route.snapshot.queryParamMap.get('campusId');
    if (requested) {
      this.selectCampus(requested);
    }
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.rows.set(null);
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    const from = this.fromDate.value;
    const to = this.toDate.value;
    this.receiptsClient
      .getFeeReceipts(
        campus,
        from ? utcDayStart(from) : undefined,
        to ? utcDayStart(to) : undefined,
        this.methodFilter() ?? undefined,
        this.sectionName() ?? undefined,
      )
      .subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  reverse(): void {
    const value = this.form.getRawValue();
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.receiptsClient
      .reverseFeeReceipt(value.receiptId, new ReverseFeeReceiptCommand({ receiptId: value.receiptId, reason: value.reason }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          // resetForm also clears the submitted state, so the emptied required fields are not left in red.
          this.formDirective()?.resetForm({ receiptId: '', reason: '' });
          this.toast.success($localize`:@@fees.receipts.reversedToast:The receipt is reversed and the balance is back on the invoice.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
