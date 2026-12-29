import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  DecideFeeConcessionCommand,
  FeeConcessionDecision,
  FeeConcessionDto,
  FeeConcessionKind,
  FeeConcessionStatus,
  FeeConcessionsClient,
  FeeDiscountType,
  FeeHeadDto,
  FeeHeadsClient,
  SiblingRankDto,
  ProposeFeeConcessionCommand,
  RevokeFeeConcessionCommand,
  StudentDirectoryItemDto,
  StudentsClient,
} from '../../web-api-client';
import {
  concessionDiscountOn,
  concessionDisplayStatus,
  ConcessionDisplayStatus,
  CONCESSION_EXPIRED,
  CONCESSION_ACADEMIC_YEAR_MAX_LENGTH,
  CONCESSION_MAX_PERCENT,
  CONCESSION_REASON_MAX_LENGTH,
  concessionDiscountLabel,
  concessionHeadsLabel,
  concessionKindLabel,
  concessionStatusLabel,
} from './fee-concessions.logic';
import { sendFeeChange } from './fee-change';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/**
 * Fee concessions of a campus (EDP-40): the concessions proposed for its students, and a form that proposes one. A proposed
 * concession waits for approval. The server checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-fee-concessions-page',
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
  templateUrl: './fee-concessions.page.html',
  styleUrl: './fee-concessions.page.css',
})
export class FeeConcessionsPage {
  private readonly concessions = inject(FeeConcessionsClient);
  private readonly students = inject(StudentsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly feeHeadsClient = inject(FeeHeadsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly studentOptions = signal<readonly StudentDirectoryItemDto[]>([]);
  readonly feeHeads = signal<readonly FeeHeadDto[]>([]);
  readonly rows = signal<readonly FeeConcessionDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** The filters above the table (EDP-40): null means all. Applied to the rows already loaded for the campus. */
  readonly statusFilter = signal<ConcessionDisplayStatus | null>(null);
  readonly kindFilter = signal<FeeConcessionKind | null>(null);
  readonly yearFilter = signal<string | null>(null);
  /** The academic years the loaded concessions name, for the year filter (EDP-40). */
  protected readonly academicYears = computed(() => [...new Set((this.rows() ?? []).map((c) => c.academicYear))].sort((a, b) => a.localeCompare(b)));
  protected readonly visibleRows = computed(() => {
    const status = this.statusFilter();
    const kind = this.kindFilter();
    const year = this.yearFilter();
    return (this.rows() ?? []).filter(
      (c) => (status === null || this.displayStatus(c) === status) && (kind === null || c.kind === kind) && (year === null || c.academicYear === year),
    );
  });

  /** The concession whose details are open below the table (EDP-40), and the sibling rank of its student once loaded. */
  readonly selected = signal<FeeConcessionDto | null>(null);
  readonly siblingRank = signal<SiblingRankDto | null>(null);
  /** The fee the preview applies the discount to. The server does not compute it here; it is a sample amount the user types. */
  readonly sampleFee = new FormControl(1000, { nonNullable: true, validators: [Validators.min(0)] });
  /** The typed sample as a signal: a computed does not see a form control's value change. */
  private readonly sampleAmount = toSignal(this.sampleFee.valueChanges, { initialValue: this.sampleFee.value });
  protected readonly previewDiscount = computed(() => {
    const row = this.selected();
    return row ? concessionDiscountOn(row, this.sampleAmount()) : 0;
  });

  /** Opens the details of a concession and reads its student's place among the siblings (EDP-40). */
  protected open(row: FeeConcessionDto): void {
    this.selected.set(row);
    this.siblingRank.set(null);
    this.concessions.getSiblingRank(row.studentId).subscribe({
      next: (rank) => this.siblingRank.set(rank),
      error: () => this.siblingRank.set(null),
    });
  }

  protected discountText(row: FeeConcessionDto): string {
    return concessionDiscountLabel(row.discountType, row.value);
  }

  protected headsText(row: FeeConcessionDto): string {
    return concessionHeadsLabel(row.feeHeadCodes);
  }

  protected closeDetails(): void {
    this.selected.set(null);
    this.siblingRank.set(null);
  }

  /** The reason an approver gives for a decision or a revocation. The server requires it, so the form requires it too. */
  readonly decisionReason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(CONCESSION_REASON_MAX_LENGTH)] });

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<FeeConcessionDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<FeeConcessionDto>>>('actionsCell');

  /** Today as yyyy-mm-dd in the user's time zone, for the Expired status. */
  private readonly today = dateKey(new Date());

  protected displayStatus(row: FeeConcessionDto): ConcessionDisplayStatus {
    return concessionDisplayStatus(row, this.today);
  }

  /** Shows a student's name and admission number in place of the id the concession carries. */
  protected studentName(studentId: string): string {
    const student = this.studentOptions().find((s) => s.id === studentId);
    if (!student) {
      return studentId;
    }

    const name = `${student.firstName} ${student.lastName}`;
    return student.admissionNumber ? `${name} (${student.admissionNumber})` : name;
  }

  /** Shows a campus's name in place of the id the concession carries (EDP-40). */
  protected campusName(campusId: string): string {
    return this.campuses().find((c) => c.id === campusId)?.name ?? campusId;
  }

  protected readonly columns = computed<DataTableColumn<FeeConcessionDto>[]>(() => [
    { key: 'campus', header: $localize`:@@fees.concession.colCampus:Campus`, valueFn: (c) => this.campusName(c.campusId), sortable: true },
    { key: 'student', header: $localize`:@@fees.concession.studentNumber:Student and admission number`, valueFn: (c) => this.studentName(c.studentId), sortable: true },
    { key: 'year', header: $localize`:@@fees.concession.colYear:Academic year`, valueFn: (c) => c.academicYear, sortable: true },
    { key: 'kind', header: $localize`:@@fees.concession.kind:Kind`, valueFn: (c) => concessionKindLabel(c.kind), sortable: true },
    { key: 'discount', header: $localize`:@@fees.concession.discount:Discount`, valueFn: (c) => concessionDiscountLabel(c.discountType, c.value) },
    { key: 'valid', header: $localize`:@@fees.concession.valid:Valid`, valueFn: (c) => `${c.validFrom.toISOString().slice(0, 10)} – ${c.validTo.toISOString().slice(0, 10)}` },
    { key: 'heads', header: $localize`:@@fees.concession.heads:Applicable heads`, valueFn: (c) => concessionHeadsLabel(c.feeHeadCodes) },
    { key: 'status', header: $localize`:@@fees.concession.statusColumn:Status`, valueFn: (c) => concessionStatusLabel(this.displayStatus(c)), sortable: true, cell: this.statusCell() },
    { key: 'reason', header: $localize`:@@fees.concession.reason:Reason`, valueFn: (c) => c.reason },
    { key: 'actions', header: $localize`:@@fees.concession.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  protected readonly statusOptions: readonly ConcessionDisplayStatus[] = [...Object.values(FeeConcessionStatus), CONCESSION_EXPIRED];
  protected readonly pendingStatus = FeeConcessionStatus.Pending;
  protected readonly approvedStatus = FeeConcessionStatus.Approved;
  protected readonly approveDecision = FeeConcessionDecision.Approve;
  protected readonly rejectDecision = FeeConcessionDecision.Reject;
  protected readonly statusLabel = concessionStatusLabel;

  /** The form that proposes a concession. Its limits are the server's. */
  readonly form = this.formBuilder.nonNullable.group({
    studentId: ['', Validators.required],
    kind: [FeeConcessionKind.Merit as FeeConcessionKind, Validators.required],
    feeHeadIds: [[] as string[]],
    discountType: [FeeDiscountType.Percent as FeeDiscountType, Validators.required],
    value: [0, [Validators.required, Validators.min(0.01)]],
    academicYear: ['', [Validators.required, Validators.maxLength(CONCESSION_ACADEMIC_YEAR_MAX_LENGTH)]],
    validFrom: [null as Date | null, Validators.required],
    validTo: [null as Date | null, Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(CONCESSION_REASON_MAX_LENGTH)]],
  });

  protected readonly kindOptions = Object.values(FeeConcessionKind);
  protected readonly discountOptions = Object.values(FeeDiscountType);
  protected readonly kindLabel = concessionKindLabel;
  protected readonly discountLabel = (type: FeeDiscountType) =>
    type === FeeDiscountType.Percent
      ? $localize`:@@fees.concession.discount.percent:Percent`
      : $localize`:@@fees.concession.discount.amount:Amount`;
  protected readonly maxReason = CONCESSION_REASON_MAX_LENGTH;
  protected readonly maxAcademicYear = CONCESSION_ACADEMIC_YEAR_MAX_LENGTH;
  protected readonly maxPercent = CONCESSION_MAX_PERCENT;

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), requestedCampusId());
    this.feeHeadsClient.getFeeHeads().subscribe({
      next: (list) => this.feeHeads.set(list),
      error: () => this.feeHeads.set([]),
    });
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
    this.students.getDirectory(undefined, campus, undefined, undefined, undefined, undefined, undefined).subscribe({
      next: (list) => this.studentOptions.set(list),
      error: () => this.studentOptions.set([]),
    });
    this.concessions.getFeeConcessions(campus, undefined, undefined, undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Approves or rejects a pending concession. The approver's reason is required (EDP-40). */
  protected decide(row: FeeConcessionDto, decision: FeeConcessionDecision): void {
    if (!this.reasonIsValid()) {
      return;
    }

    const message =
      decision === FeeConcessionDecision.Approve
        ? $localize`:@@fees.concession.approved:The concession is approved.`
        : $localize`:@@fees.concession.rejected:The concession is rejected.`;
    sendFeeChange(
      this.concessions.decideFeeConcession(row.id, new DecideFeeConcessionCommand({ concessionId: row.id, decision, reason: this.decisionReason.value })),
      this.saving,
      this.toast,
      message,
      () => this.afterChange(),
    );
  }

  /** Revokes an approved concession from today. Past invoices stay as they are (EDP-40). */
  protected revoke(row: FeeConcessionDto): void {
    if (!this.reasonIsValid()) {
      return;
    }

    const today = new Date();
    today.setHours(0, 0, 0, 0);
    // The server's rule: it revokes only from a day after the first valid day. Valid-from arrives as UTC midnight of that day.
    if (dateKey(today) <= row.validFrom.toISOString().slice(0, 10)) {
      this.toast.error($localize`:@@fees.concession.notStarted:A concession can be revoked only after its first valid day.`);
      return;
    }

    sendFeeChange(
      this.concessions.revokeFeeConcession(row.id, new RevokeFeeConcessionCommand({ concessionId: row.id, effectiveDate: today, reason: this.decisionReason.value })),
      this.saving,
      this.toast,
      $localize`:@@fees.concession.revokedDone:The concession is revoked from today.`,
      () => this.afterChange(),
    );
  }

  /** Clears the decision reason and reloads the list after an approval, rejection or revocation. */
  private afterChange(): void {
    this.decisionReason.reset('');
    this.load();
  }

  private reasonIsValid(): boolean {
    if (this.decisionReason.invalid) {
      this.decisionReason.markAsTouched();
      return false;
    }
    return true;
  }

  propose(): void {
    const campus = this.campusId();
    const value = this.form.getRawValue();
    const percentTooHigh = value.discountType === FeeDiscountType.Percent && value.value > CONCESSION_MAX_PERCENT;
    const datesOutOfOrder = !!value.validFrom && !!value.validTo && value.validTo < value.validFrom;
    if (campus === null || this.form.invalid || percentTooHigh || datesOutOfOrder) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.concessions
      .proposeFeeConcession(
        new ProposeFeeConcessionCommand({
          studentId: value.studentId,
          campusId: campus,
          kind: value.kind,
          academicYear: value.academicYear.trim(),
          feeHeadIds: value.feeHeadIds,
          discountType: value.discountType,
          value: value.value,
          validFrom: value.validFrom!,
          validTo: value.validTo!,
          reason: value.reason,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.patchValue({ value: 0, reason: '', feeHeadIds: [], validFrom: null, validTo: null });
          this.toast.success($localize`:@@fees.concession.proposed:The concession is proposed and waits for approval.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
