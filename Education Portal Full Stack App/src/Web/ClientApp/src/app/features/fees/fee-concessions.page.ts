import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  DecideFeeConcessionCommand,
  FeeConcessionDecision,
  FeeConcessionDto,
  FeeConcessionStatus,
  FeeConcessionsClient,
  ModuleCode,
  RevokeFeeConcessionCommand,
  SiblingRankDto,
  StudentDirectoryItemDto,
  StudentsClient,
} from '../../web-api-client';
import {
  concessionDiscountOn,
  concessionDisplayStatus,
  ConcessionDisplayStatus,
  CONCESSION_REASON_MAX_LENGTH,
  concessionDiscountLabel,
  concessionHeadsLabel,
  concessionKindLabel,
  concessionStatusLabel,
} from './fee-concessions.logic';
import { ReasonDialog, ReasonDialogData } from '../finance-shared/reason.dialog';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * Fee concessions of a campus (EDP-40): the concessions proposed for its students, and the approver's decisions on them,
 * each with a reason. Proposing one has its own page. The server checks every rule again.
 */
@Component({
  selector: 'app-fee-concessions-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
    DataTableComponent,
    EmptyStateComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-concessions.page.html',
  styleUrl: './fee-concessions.page.css',
})
export class FeeConcessionsPage {
  protected readonly fabModule = ModuleCode.Fees;
  private readonly concessions = inject(FeeConcessionsClient);
  private readonly students = inject(StudentsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  /** What the user may do on this campus; the server checks it again. */
  protected readonly canPropose = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Create, this.campusId() ?? undefined));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Approve, this.campusId() ?? undefined));
  readonly studentOptions = signal<readonly StudentDirectoryItemDto[]>([]);
  readonly rows = signal<readonly FeeConcessionDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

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
    { key: 'year', filter: true, header: $localize`:@@fees.concession.colYear:Academic year`, valueFn: (c) => c.academicYear, sortable: true },
    { key: 'kind', filter: true, header: $localize`:@@fees.concession.kind:Kind`, valueFn: (c) => concessionKindLabel(c.kind), sortable: true },
    { key: 'discount', header: $localize`:@@fees.concession.discount:Discount`, valueFn: (c) => concessionDiscountLabel(c.discountType, c.value) },
    { key: 'valid', header: $localize`:@@fees.concession.valid:Valid`, valueFn: (c) => `${c.validFrom.toISOString().slice(0, 10)} – ${c.validTo.toISOString().slice(0, 10)}` },
    { key: 'heads', header: $localize`:@@fees.concession.heads:Applicable heads`, valueFn: (c) => concessionHeadsLabel(c.feeHeadCodes) },
    { key: 'status', filter: true, header: $localize`:@@fees.concession.statusColumn:Status`, valueFn: (c) => concessionStatusLabel(this.displayStatus(c)), sortable: true, cell: this.statusCell() },
    { key: 'reason', header: $localize`:@@fees.concession.reason:Reason`, valueFn: (c) => c.reason },
    { key: 'actions', header: $localize`:@@fees.concession.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  protected readonly pendingStatus = FeeConcessionStatus.Pending;
  protected readonly approvedStatus = FeeConcessionStatus.Approved;
  protected readonly approveDecision = FeeConcessionDecision.Approve;
  protected readonly rejectDecision = FeeConcessionDecision.Reject;
  protected readonly statusLabel = concessionStatusLabel;

  protected readonly kindLabel = concessionKindLabel;

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id), requestedCampusId());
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
    const approve = decision === FeeConcessionDecision.Approve;
    this.askReason(
      row,
      approve ? $localize`:@@fees.concession.approveHeading:Approve the concession` : $localize`:@@fees.concession.rejectHeading:Reject the concession`,
      (reason) => this.concessions.decideFeeConcession(row.id, new DecideFeeConcessionCommand({ concessionId: row.id, decision, reason })),
      approve ? $localize`:@@fees.concession.approved:The concession is approved.` : $localize`:@@fees.concession.rejected:The concession is rejected.`,
    );
  }

  /** Revokes an approved concession from today. Past invoices stay as they are (EDP-40). */
  protected revoke(row: FeeConcessionDto): void {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    // The server's rule: it revokes only from a day after the first valid day. Valid-from arrives as UTC midnight of that day.
    if (dateKey(today) <= row.validFrom.toISOString().slice(0, 10)) {
      this.toast.error($localize`:@@fees.concession.notStarted:A concession can be revoked only after its first valid day.`);
      return;
    }

    this.askReason(
      row,
      $localize`:@@fees.concession.revokeHeading:Revoke the concession from today`,
      (reason) => this.concessions.revokeFeeConcession(row.id, new RevokeFeeConcessionCommand({ concessionId: row.id, effectiveDate: today, reason })),
      $localize`:@@fees.concession.revokedDone:The concession is revoked from today.`,
    );
  }

  private askReason(row: FeeConcessionDto, title: string, send: (reason: string) => Observable<unknown>, done: string): void {
    const item = `${this.studentName(row.studentId)} · ${this.discountText(row)} · ${row.academicYear}`;
    this.dialog
      .open<ReasonDialog, ReasonDialogData, boolean>(ReasonDialog, { ...FORM_DIALOG, data: { title, item, maxLength: CONCESSION_REASON_MAX_LENGTH, send, done } })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }
}
