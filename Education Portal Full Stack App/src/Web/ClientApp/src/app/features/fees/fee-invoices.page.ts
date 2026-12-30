import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { paymentMethodLabel } from './fee-counter.logic';
import { formatLocalDate } from '../../core/i18n/local-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { problemMessages } from '../../core/http/problem-details';
import { saveFile } from '../../shared/files/save-file';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { classLevelLabel } from '../school-page/school-page.labels';
import { FeeReasonDialogComponent, FeeReasonDialogData } from './fee-reason-dialog.component';
import { FeeSplitDialogComponent, FeeSplitDialogData } from './fee-split-dialog.component';
import { countryTermLabel } from '../../shared/regional/country-terms';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccrueLateFinesCommand,
  BillFeesCommand,
  CampusesClient,
  ClassLevel,
  CountryPacksClient,
  FeeInvoiceDetailDto,
  FeeInvoiceDetailInstallment,
  FeeInvoiceDetailLateFine,
  FeeInvoiceDetailLine,
  FeeInvoiceDetailReceipt,
  FeeInvoiceDto,
  FeeInvoicesClient,
  FeeInvoiceStatus,
  SplitFeeInvoiceCommand,
  VoidFeeInvoiceCommand,
  WaiveLateFineCommand,
} from '../../web-api-client';
import {
  ACADEMIC_YEAR_MAX_LENGTH,
  SECTION_MAX_LENGTH,
  BILLING_PERIOD_PATTERN,
  canCollectInvoice,
  canSplitInvoice,
  canVoidInvoice,
  canWaiveLateFine,
  INVOICE_STATUSES,
  invoiceStatusLabel,
} from './fee-invoices.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/**
 * Fee invoices of a campus (EDP-41): the invoices of one billing period, a form that bills a period, and the action that
 * accrues late fines. The server checks every rule again; the forms mirror its limits first.
 */
@Component({
  selector: 'app-fee-invoices-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-invoices.page.html',
  styleUrl: './fee-invoices.page.css',
})
export class FeeInvoicesPage {
  private readonly invoices = inject(FeeInvoicesClient);
  private readonly countryPacks = inject(CountryPacksClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly locale = inject(LocaleService);
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeInvoiceDto>>>('actionsCell');
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly billingPeriod = signal<string | null>(null);
  /** The status filter: null shows every status (EDP-41). The server filters by it. */
  protected readonly statusFilter = signal<FeeInvoiceStatus | null>(null);
  protected readonly statusOptions = INVOICE_STATUSES;
  /** The overdue-only filter: when on, the server lists only the overdue invoices (EDP-41). */
  protected readonly overdueOnly = signal(false);
  /** The billing period filter, YYYY-MM. Empty lists every period. The form mirrors the server's pattern. */
  readonly periodFilter = this.formBuilder.nonNullable.control('', Validators.pattern(BILLING_PERIOD_PATTERN));
  /** The section filter, such as A: the invoices of students in that section for their year. Empty lists every section. */
  readonly sectionFilter = this.formBuilder.nonNullable.control('', Validators.maxLength(SECTION_MAX_LENGTH));
  protected readonly sectionName = signal<string | null>(null);
  /** The grade filter: null lists every grade. */
  protected readonly gradeFilter = signal<ClassLevel | null>(null);
  protected readonly levelOptions = Object.values(ClassLevel);
  protected readonly levelLabel = classLevelLabel;
  readonly rows = signal<readonly FeeInvoiceDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  protected readonly columns = computed<DataTableColumn<FeeInvoiceDto>[]>(() => [
    { key: 'number', header: $localize`:@@fees.column.number:Invoice`, valueFn: (i) => i.number, sortable: true },
    { key: 'period', header: $localize`:@@fees.column.period:Period`, valueFn: (i) => i.billingPeriod, sortable: true },
    { key: 'due', header: $localize`:@@fees.column.due:Due date`, valueFn: (i) => i.dueDate.toISOString().slice(0, 10), sortable: true },
    { key: 'student', header: $localize`:@@fees.column.student:Student`, valueFn: (i) => i.studentName ?? '', sortable: true },
    { key: 'section', header: $localize`:@@fees.column.section:Section`, valueFn: (i) => i.section ?? '', sortable: true },
    { key: 'gross', header: $localize`:@@fees.column.gross:Gross`, valueFn: (i) => i.gross.toFixed(i.currencyDecimals), sortable: true },
    { key: 'discount', header: $localize`:@@fees.column.discount:Discount`, valueFn: (i) => i.discount.toFixed(i.currencyDecimals), sortable: true },
    { key: 'tax', header: $localize`:@@fees.column.tax:Tax`, valueFn: (i) => i.tax.toFixed(i.currencyDecimals), sortable: true },
    { key: 'net', header: $localize`:@@fees.column.net:Net`, valueFn: (i) => i.net.toFixed(i.currencyDecimals), sortable: true },
    { key: 'paid', header: $localize`:@@fees.column.paid:Paid`, valueFn: (i) => i.paid.toFixed(i.currencyDecimals), sortable: true },
    { key: 'lateFine', header: $localize`:@@fees.column.lateFine:Late fine`, valueFn: (i) => i.lateFine.toFixed(i.currencyDecimals) },
    { key: 'balance', header: $localize`:@@fees.column.balance:Balance`, valueFn: (i) => i.balance.toFixed(i.currencyDecimals), sortable: true },
    { key: 'status', header: $localize`:@@fees.column.status:Status`, valueFn: (i) => invoiceStatusLabel(i.status), sortable: true },
    { key: 'actions', header: $localize`:@@fees.actions.column:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  /** The billing form: the academic year and the billing period (YYYY-MM) to bill. */
  readonly billForm = this.formBuilder.nonNullable.group({
    academicYear: ['', [Validators.required, Validators.maxLength(ACADEMIC_YEAR_MAX_LENGTH)]],
    billingPeriod: ['', [Validators.required, Validators.pattern(BILLING_PERIOD_PATTERN)]],
    level: [null as ClassLevel | null],
    section: ['', Validators.maxLength(SECTION_MAX_LENGTH)],
  });

  protected readonly maxAcademicYear = ACADEMIC_YEAR_MAX_LENGTH;

  constructor() {
    this.loadDocumentTerms();
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), requestedCampusId());
  }

  protected statusLabel(status: FeeInvoiceStatus): string {
    return invoiceStatusLabel(status);
  }

  /** Filters the list by status. The server applies the filter, so the list reloads. */
  selectStatus(status: FeeInvoiceStatus | null): void {
    this.statusFilter.set(status);
    this.load();
  }

  /** Filters the list by billing period once the typed period is valid (empty shows every period). */
  selectBillingPeriod(): void {
    const value = this.periodFilter.value.trim();
    if (this.periodFilter.invalid) {
      this.periodFilter.markAsTouched();
      return;
    }
    this.billingPeriod.set(value === '' ? null : value);
    this.load();
  }

  /** Filters the list by section once the typed name is within the limit (empty shows every section). */
  selectSection(): void {
    if (this.sectionFilter.invalid) {
      this.sectionFilter.markAsTouched();
      return;
    }
    const value = this.sectionFilter.value.trim();
    this.sectionName.set(value === '' ? null : value);
    this.load();
  }

  /** Filters the list by grade. The server applies the filter, so the list reloads. */
  selectGrade(level: ClassLevel | null): void {
    this.gradeFilter.set(level);
    this.load();
  }

  /** Lists only the overdue invoices when on. The server applies the filter, so the list reloads. */
  selectOverdueOnly(checked: boolean): void {
    this.overdueOnly.set(checked);
    this.load();
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.rows.set(null);
    this.load();
  }

  /** The regional document words of the school's country pack, shown under the title (EDP-27). Empty for the generic wording. */
  protected readonly documentTerms = signal<readonly string[]>([]);

  protected loadDocumentTerms(): void {
    this.countryPacks.getCurrentSchoolCountryPack().subscribe({
      next: (pack) => this.documentTerms.set((pack?.terminology ?? []).map(countryTermLabel)),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.invoices.getFeeInvoices(campus, this.billingPeriod() ?? undefined, this.statusFilter() ?? undefined, this.overdueOnly() || undefined, this.gradeFilter() ?? undefined, this.sectionName() ?? undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  bill(): void {
    const campus = this.campusId();
    if (campus === null || this.billForm.invalid) {
      this.billForm.markAllAsTouched();
      return;
    }

    const value = this.billForm.getRawValue();
    this.saving.set(true);
    this.invoices.billFees(new BillFeesCommand({ campusId: campus, academicYear: value.academicYear, billingPeriod: value.billingPeriod, level: (value.level ?? undefined) as unknown as BillFeesCommand['level'], section: value.section.trim() || undefined })).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success($localize`:@@fees.billed:The period is billed.`);
        this.billingPeriod.set(value.billingPeriod);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  /** Asks for the number of installments, then splits the invoice. The server refuses one already split. */
  split(invoice: FeeInvoiceDto): void {
    this.dialog
      .open<FeeSplitDialogComponent, FeeSplitDialogData, number>(FeeSplitDialogComponent, { data: { number: invoice.number }, width: '360px' })
      .afterClosed()
      .subscribe((count) => {
        if (count !== undefined) {
          this.run(this.invoices.splitFeeInvoice(invoice.id, new SplitFeeInvoiceCommand({ invoiceId: invoice.id, count })),
            $localize`:@@fees.split.done:The invoice is split into installments.`);
        }
      });
  }

  /** Asks for a reason, then voids the invoice. The server keeps it and refuses one with payments. */
  voidInvoice(invoice: FeeInvoiceDto): void {
    this.askReason(invoice, $localize`:@@fees.void.heading:Void an invoice`, $localize`:@@fees.void.submit:Void invoice`, (reason) =>
      this.run(this.invoices.voidFeeInvoice(invoice.id, new VoidFeeInvoiceCommand({ invoiceId: invoice.id, reason })),
        $localize`:@@fees.void.done:The invoice is voided.`),
    );
  }

  /** Asks for a reason, then waives the unpaid late fine. */
  waiveLateFine(invoice: FeeInvoiceDto): void {
    this.askReason(invoice, $localize`:@@fees.waive.heading:Waive the late fine`, $localize`:@@fees.waive.submit:Waive fine`, (reason) =>
      this.run(this.invoices.waiveLateFine(invoice.id, new WaiveLateFineCommand({ invoiceId: invoice.id, reason })),
        $localize`:@@fees.waive.done:The late fine is waived.`),
    );
  }

  private askReason(invoice: FeeInvoiceDto, title: string, action: string, then: (reason: string) => void): void {
    this.dialog
      .open<FeeReasonDialogComponent, FeeReasonDialogData, string>(FeeReasonDialogComponent, { data: { title, action, number: invoice.number }, width: '420px' })
      .afterClosed()
      .subscribe((reason) => {
        if (reason) {
          then(reason);
        }
      });
  }

  private run(request: Observable<void>, done: string): void {
    this.saving.set(true);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  protected readonly canSplit = canSplitInvoice;
  protected readonly canVoid = canVoidInvoice;
  protected readonly canWaive = canWaiveLateFine;

  protected readonly canCollect = canCollectInvoice;

  /** The invoice open in the detail panel, with its lines and receipts (EDP-41). */
  protected readonly detail = signal<FeeInvoiceDetailDto | null>(null);
  protected readonly detailError = signal<string | null>(null);

  /** An amount of the open invoice with the decimals of the school's currency. */
  protected money(amount: number): string {
    return amount.toFixed(this.detail()?.currencyDecimals ?? 2);
  }

  protected readonly detailLineColumns: DataTableColumn<FeeInvoiceDetailLine>[] = [
    { key: 'feeHead', header: $localize`:@@fees.detail.feeHead:Fee head`, valueFn: (l) => l.feeHeadName, sortable: true },
    { key: 'amount', header: $localize`:@@fees.column.gross:Gross`, valueFn: (l) => this.money(l.amount), sortable: true },
    { key: 'discount', header: $localize`:@@fees.column.discount:Discount`, valueFn: (l) => this.money(l.discount), sortable: true },
    { key: 'tax', header: $localize`:@@fees.column.tax:Tax`, valueFn: (l) => this.money(l.tax), sortable: true },
    { key: 'net', header: $localize`:@@fees.column.net:Net`, valueFn: (l) => this.money(l.net), sortable: true },
    { key: 'lateFine', header: $localize`:@@fees.column.lateFine:Late fine`, valueFn: (l) => this.money(l.lateFine) },
  ];

  protected readonly detailInstallmentColumns: DataTableColumn<FeeInvoiceDetailInstallment>[] = [
    { key: 'sequence', header: $localize`:@@fees.installment.number:Installment`, valueFn: (i) => i.sequence },
    { key: 'due', header: $localize`:@@fees.column.due:Due date`, valueFn: (i) => i.dueDate.toISOString().slice(0, 10) },
    { key: 'amount', header: $localize`:@@fees.receipt.amount:Amount`, valueFn: (i) => this.money(i.amount) },
  ];

  protected readonly detailLateFineColumns: DataTableColumn<FeeInvoiceDetailLateFine>[] = [
    { key: 'changedAt', header: $localize`:@@fees.detail.fineChangedAt:Changed on`, valueFn: (f) => formatLocalDate(f.changedAt, this.locale.culture, this.locale.userTimeZone, 'dateTime') },
    { key: 'from', header: $localize`:@@fees.detail.fineFrom:From`, valueFn: (f) => this.money(f.from) },
    { key: 'to', header: $localize`:@@fees.detail.fineTo:To`, valueFn: (f) => this.money(f.to) },
  ];

  protected readonly detailReceiptColumns: DataTableColumn<FeeInvoiceDetailReceipt>[] = [
    { key: 'number', header: $localize`:@@fees.receipt.number:Receipt`, valueFn: (r) => r.number, sortable: true },
    { key: 'date', header: $localize`:@@fees.receipt.date:Date`, valueFn: (r) => r.receivedOn.toISOString().slice(0, 10), sortable: true },
    { key: 'amount', header: $localize`:@@fees.receipt.amount:Amount`, valueFn: (r) => this.money(r.amount), sortable: true },
    { key: 'method', header: $localize`:@@fees.receipt.method:Method`, valueFn: (r) => paymentMethodLabel(r.method), sortable: true },
    { key: 'reference', header: $localize`:@@fees.receipt.reference:Reference`, valueFn: (r) => r.reference ?? '' },
    { key: 'collectedBy', header: $localize`:@@fees.receipt.collectedBy:Collected by`, valueFn: (r) => r.collectedBy },
  ];

  /** Opens the detail panel of one invoice. */
  openDetail(invoice: FeeInvoiceDto): void {
    this.detailError.set(null);
    this.invoices.getFeeInvoice(invoice.id).subscribe({
      next: (detail) => this.detail.set(detail),
      error: (error: unknown) => this.detailError.set(problemMessages(error)[0]),
    });
  }

  /** Opens the counter with this invoice chosen, so a clerk can take the payment (EDP-41). Only invoices with a balance can be collected. */
  protected collect(invoice: FeeInvoiceDto): void {
    void this.router.navigate(['/fees/counter'], { queryParams: { invoice: invoice.id, campus: invoice.campusId } });
  }

  /** Downloads the invoice as a PDF file (EDP-41). The server checks the campus and the View right. */
  /** Downloads one PDF with a page per invoice of the chosen campus and billing period (EDP-41). */
  downloadBatchPdf(): void {
    const campus = this.campusId();
    const period = this.billForm.controls.billingPeriod.value.trim();
    const { level, section } = this.billForm.getRawValue();
    if (campus === null || !BILLING_PERIOD_PATTERN.test(period) || this.billForm.controls.section.invalid) {
      this.billForm.controls.billingPeriod.markAsTouched();
      this.billForm.controls.section.markAsTouched();
      return;
    }
    this.invoices.getFeeInvoicesPdf(campus, period, level ?? undefined, section.trim() || undefined).subscribe({
      next: (file) => this.saveFile(file.data, `fee-invoices-${period}.pdf`),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected downloadPdf(invoice: FeeInvoiceDto): void {
    this.invoices.getFeeInvoicePdf(invoice.id).subscribe({
      next: (file) => this.saveFile(file.data, `${invoice.number}.pdf`),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /**
   * Shows the invoice PDF in a new tab (EDP-41). The tab is opened on the click, before the file arrives, so the browser does
   * not block it; where it is blocked anyway the file is downloaded instead.
   */
  protected previewPdf(invoice: FeeInvoiceDetailDto): void {
    const tab = this.document.defaultView?.open('', '_blank') ?? null;
    if (tab) {
      tab.opener = null;
    }
    this.invoices.getFeeInvoicePdf(invoice.id).subscribe({
      next: (file) => {
        if (tab) {
          tab.location.href = URL.createObjectURL(new Blob([file.data], { type: 'application/pdf' }));
        } else {
          this.saveFile(file.data, `${invoice.number}.pdf`);
        }
      },
      error: (error: unknown) => {
        tab?.close();
        this.toast.error(error);
      },
    });
  }

  private saveFile(data: Blob, fileName: string): void {
    saveFile(this.document, data, fileName);
  }

  protected accrueLateFines(): void {
    this.saving.set(true);
    this.invoices.accrueLateFines(new AccrueLateFinesCommand()).subscribe({
      next: (count) => {
        this.saving.set(false);
        this.toast.success($localize`:@@fees.lateFinesAccrued:Late fines are accrued on ${count}:INTERPOLATION: invoices.`);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
