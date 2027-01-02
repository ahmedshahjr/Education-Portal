import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ReasonDialog, ReasonDialogData } from '../finance-shared/reason.dialog';
import { ToastService } from '../../shared/services/toast.service';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  JournalStatus,
  JournalVoucherDetailDto,
  JournalVoucherDto,
  JournalVouchersClient,
  ReverseJournalVoucherCommand,
} from '../../web-api-client';
import { isVoucherBetween, REVERSAL_REASON_MAX_LENGTH, voucherDateKey } from './vouchers.logic';
import { VoucherAttachmentsComponent } from './voucher-attachments.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/**
 * Manual journal vouchers (EDP-45): the school's vouchers with their details, the approval of a voucher by a second person,
 * and a reversal with a reason. Posting a voucher has its own page.
 */
@Component({
  selector: 'app-vouchers-page',
  imports: [
    DataTableComponent,
    MatTableModule,
    DecimalPipe,
    LocalDatePipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    VoucherAttachmentsComponent,
    CreateFabComponent,
    FilterBarComponent,],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vouchers.page.html',
  styleUrl: './vouchers.page.css',
})
export class VouchersPage {
  protected readonly fabModule = MODULE_CODES.accounting;
  private readonly vouchersClient = inject(JournalVouchersClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);

  protected readonly vouchers = signal<JournalVoucherDto[]>([]);
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly errors = signal<string[]>([]);
  protected readonly saving = signal(false);

  /** Whether the user may post a voucher on any campus; the server checks the voucher's own campus. */
  protected readonly canPost = computed(() => this.rights.can(MODULE_CODES.accounting, AccessRight.Create));
  /** The dates above the list, the voucher whose details are open, and its reversal lookup (EDP-45). */
  protected readonly fromDate = signal('');
  protected readonly toDate = signal('');
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly shownVouchers = computed(() => this.vouchers().filter((v) => isVoucherBetween(v, this.fromDate(), this.toDate())));
  protected readonly detail = signal<JournalVoucherDetailDto | null>(null);

  protected campusName(campusId: string): string {
    return this.campuses().find((c) => c.id === campusId)?.name ?? '—';
  }

  protected dateText(value: Date | string): string {
    return voucherDateKey(value);
  }

  /** Totals of the open voucher's lines, so a reader can see it balances (EDP-45). */
  protected totalDebit(detail: JournalVoucherDetailDto): number {
    return detail.lines.reduce((sum, line) => sum + line.debit, 0);
  }

  protected totalCredit(detail: JournalVoucherDetailDto): number {
    return detail.lines.reduce((sum, line) => sum + line.credit, 0);
  }

  /** The number of the voucher a reversal undoes, for the details (EDP-45). */
  protected reversedNumber(reversesId: string | undefined): string | null {
    if (!reversesId) {
      return null;
    }
    return this.vouchers().find((v) => v.id === reversesId)?.number ?? null;
  }

  /** Opens a voucher's lines below the list (EDP-45). */
  protected open(voucher: JournalVoucherDto): void {
    this.openById(voucher.id);
  }

  /** Opens a voucher by its id, also when the list does not show it (EDP-59). */
  protected openById(id: string): void {
    this.vouchersClient.getVoucher(undefined, id).subscribe({
      next: (detail) => this.detail.set(detail),
      error: (error: unknown) => {
        // A voucher that did not load must not stay on screen as if it were the one asked for.
        this.detail.set(null);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected closeDetails(): void {
    this.detail.set(null);
  }

  /** Prints the open voucher only: the print stylesheet hides the rest of the page (EDP-45). */
  protected print(): void {
    window.print();
  }

  /** Only a posted voucher is reversed, by a person with the Approve right on its campus. The server refuses the poster's own. */
  protected canReverse(voucher: JournalVoucherDto): boolean {
    return voucher.status === JournalStatus.Posted && this.rights.can(MODULE_CODES.accounting, AccessRight.Approve, voucher.campusId);
  }

  /**
   * Only a second person with the Approve right on the voucher's campus may approve it (EDP-90). The server checks again.
   */
  protected canApprove(detail: JournalVoucherDetailDto): boolean {
    return (
      detail.voucher.status === JournalStatus.Posted &&
      !detail.voucher.approvedAt &&
      !detail.audit.postedByMe &&
      this.rights.can(MODULE_CODES.accounting, AccessRight.Approve, detail.voucher.campusId)
    );
  }

  /** An approval cannot be taken back, so it is asked about first. */
  protected approve({ id, number }: JournalVoucherDto): void {
    this.confirmation
      .ask({
        kind: 'question',
        title: $localize`:@@vouchers.approveTitle:Approve this voucher?`,
        item: number,
        message: $localize`:@@vouchers.approveMessage:The approval is recorded under your name and cannot be taken back.`,
        confirmLabel: $localize`:@@vouchers.approve:Approve voucher`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.sendApproval(id);
        }
      });
  }

  private sendApproval(voucherId: string): void {
    this.errors.set([]);
    this.saving.set(true);
    this.vouchersClient.approveVoucher(undefined, voucherId).subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success($localize`:@@vouchers.approved:The voucher has been approved.`);
        this.load();
        this.openById(voucherId);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  private readonly amountCell = viewChild.required<TemplateRef<DataTableCellContext<JournalVoucherDto>>>('amountCell');
  private readonly approvalCell = viewChild.required<TemplateRef<DataTableCellContext<JournalVoucherDto>>>('approvalCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<JournalVoucherDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<JournalVoucherDto>[]>(() => [
    { key: 'number', header: $localize`:@@vouchers.col.number:Number`, valueFn: (r) => r.number },
    { key: 'date', header: $localize`:@@vouchers.col.date:Date`, valueFn: (r) => voucherDateKey(r.entryDate) },
    { key: 'type', filter: true, header: $localize`:@@vouchers.col.type:Type`, valueFn: (r) => r.type },
    { key: 'source', filter: true, header: $localize`:@@vouchers.col.source:Source`, valueFn: (r) => r.source },
    { key: 'campus', filter: true, header: $localize`:@@vouchers.col.campus:Campus`, valueFn: (r) => this.campusName(r.campusId) },
    { key: 'narration', header: $localize`:@@vouchers.col.narration:Narration`, valueFn: (r) => r.narration },
    { key: 'amount', header: $localize`:@@vouchers.col.amount:Amount`, valueFn: (r) => r.amount, align: 'right', cell: this.amountCell() },
    { key: 'status', filter: true, header: $localize`:@@vouchers.col.status:Status`, valueFn: (r) => r.status },
    { key: 'approval', filter: true, header: $localize`:@@vouchers.col.approval:Approval`, valueFn: (r) => r.approvedAt ? $localize`:@@vouchers.approval.approved:Approved` : $localize`:@@vouchers.approval.none:Not approved`, cell: this.approvalCell() },
    { key: 'actions', header: $localize`:@@vouchers.col.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
    // A link from another screen (payroll's GL posting) names the voucher to open (EDP-59).
    const requested = inject(ActivatedRoute).snapshot.queryParamMap.get('voucher');
    if (requested) {
      this.openById(requested);
    }
  }

  protected load(): void {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.vouchersClient.getVouchers(undefined, undefined).subscribe({
      next: (vouchers) => this.vouchers.set(vouchers),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Asks for a reason and reverses a posted voucher. The server refuses the poster's own reversal and a second reversal. */
  protected reverse(voucher: JournalVoucherDto): void {
    this.dialog
      .open<ReasonDialog, ReasonDialogData, boolean>(ReasonDialog, {
        ...FORM_DIALOG,
        data: {
          title: $localize`:@@vouchers.reverseTitle:Reverse a voucher`,
          item: voucher.number,
          maxLength: REVERSAL_REASON_MAX_LENGTH,
          send: (reason) => this.vouchersClient.reverseVoucher(undefined, voucher.id, new ReverseJournalVoucherCommand({ reason })),
          done: $localize`:@@vouchers.reversedDone:The voucher is reversed.`,
        },
      })
      .afterClosed()
      .subscribe((saved) => {
        if (!saved) {
          return;
        }
        this.load();
        // The open voucher now has a reversal and a new status; reload it so the details are not stale.
        if (this.detail()?.voucher.id === voucher.id) {
          this.openById(voucher.id);
        }
      });
  }
}
