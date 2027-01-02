import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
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
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CampusesClient, FeeAgingBucketDto, FeeAgingReportClient, FeeAgingReportDto, FeeAgingStudentRowDto, PaymentMethod } from '../../web-api-client';
import { paymentMethodLabel } from './fee-counter.logic';
import { utcDayStart } from './fee-receipts.logic';
import { AGING_BUCKETS, AGING_SECTION_MAX_LENGTH, agingBucketLabel, agingExportUrl, lastModeLabel } from './fee-aging.logic';
import { formatFeeMoney } from './fee-money';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/**
 * Defaulter aging (EDP-42): overdue fee balances of a campus in four buckets by days past due, with the invoices behind them.
 * The server decides what each user sees; the export link is shown to everyone and the server refuses it without the Export right.
 */
@Component({
  selector: 'app-fee-aging-page',
  imports: [MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, EmptyStateComponent,
    FilterBarComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './fee-aging.page.html',
  styleUrl: './fee-aging.page.css',
})
export class FeeAgingPage {
  private readonly reportClient = inject(FeeAgingReportClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly router = inject(Router);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly report = signal<FeeAgingReportDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly columns = computed<DataTableColumn<FeeAgingStudentRowDto>[]>(() => [
    { key: 'name', header: $localize`:@@fees.aging.student:Student`, valueFn: (r) => r.studentName, sortable: true },
    { key: 'student', header: $localize`:@@fees.aging.studentNumber:Student number`, valueFn: (r) => r.studentNumber ?? '', sortable: true },
    { key: 'section', header: $localize`:@@fees.aging.section:Section`, valueFn: (r) => r.section ?? '', sortable: true },
    { key: 'current', header: $localize`:@@fees.aging.colCurrent:Current`, valueFn: (r) => this.money(r.current), sortable: true },
    { key: '1-30', header: $localize`:@@fees.aging.col1To30:1 to 30 days`, valueFn: (r) => this.money(r.overdue1To30), sortable: true },
    { key: '31-60', header: $localize`:@@fees.aging.col31To60:31 to 60 days`, valueFn: (r) => this.money(r.overdue31To60), sortable: true },
    { key: '61-plus', header: $localize`:@@fees.aging.col61Plus:61 days or more`, valueFn: (r) => this.money(r.overdue61Plus), sortable: true },
    { key: 'total', header: $localize`:@@fees.aging.total:Total outstanding`, valueFn: (r) => this.money(r.total), sortable: true },
    { key: 'lastMode', header: $localize`:@@fees.aging.lastMode:Mode of last payment`, valueFn: (r) => lastModeLabel(r.lastPaymentMethod) },
  ]);

  protected money(amount: number): string {
    return formatFeeMoney(amount, this.report());
  }

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), requestedCampusId());
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.report.set(null);
    this.load();
  }

  readonly sectionName = signal('');
  readonly bucket = signal<string | null>(null);
  readonly fromDate = signal<Date | null>(null);
  readonly toDate = signal<Date | null>(null);
  protected readonly buckets = AGING_BUCKETS;
  protected readonly maxSection = AGING_SECTION_MAX_LENGTH;

  selectSection(value: string): void {
    this.sectionName.set(value.trim());
    this.load();
  }

  readonly mode = signal<PaymentMethod | null>(null);
  protected readonly paymentMethods = Object.values(PaymentMethod);

  selectMode(value: PaymentMethod | null): void {
    this.mode.set(value);
    this.load();
  }

  protected methodLabel(method: PaymentMethod): string {
    return paymentMethodLabel(method);
  }

  openLedger(row: FeeAgingStudentRowDto): void {
    void this.router.navigate(['/fees/aging/students', row.studentId]);
  }

  selectBucket(value: string | null): void {
    this.bucket.set(value);
    this.load();
  }

  selectDates(): void {
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.reportClient.getFeeAgingReport(campus, this.sectionName() || undefined, this.bucket() ?? undefined, this.dueFromParam(), this.dueToParam(), this.mode()).subscribe({
      next: (result) => this.report.set(result),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected dueFromParam(): Date | undefined {
    const day = this.fromDate();
    return day ? utcDayStart(day) : undefined;
  }

  protected dueToParam(): Date | undefined {
    const day = this.toDate();
    return day ? utcDayStart(day) : undefined;
  }

  protected bucketLabelFor(code: string): string {
    return agingBucketLabel(code);
  }

  protected bucketLabel(bucket: FeeAgingBucketDto): string {
    return agingBucketLabel(bucket.bucket);
  }

  protected exportUrl(): string {
    return agingExportUrl(this.campusId(), this.sectionName(), this.bucket(), this.dueFromParam() ?? null, this.dueToParam() ?? null, this.mode());
  }
}
