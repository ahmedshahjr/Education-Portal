import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import {
  FormArray,
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute } from '@angular/router';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { ToastService } from '../../shared/services/toast.service';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import {
  AccessRight,
  AccountingClient,
  CampusDto,
  CampusesClient,
  JournalLineInput,
  JournalStatus,
  JournalVoucherDetailDto,
  JournalVoucherDto,
  JournalVouchersClient,
  LedgerAccountDto,
  PostJournalVoucherCommand,
  ReverseJournalVoucherCommand,
  VoucherType,
} from '../../web-api-client';
import {
  hasAtMostTwoDecimals,
  isVoucherBalanced,
  VoucherLineDraft,
  isVoucherBetween,
  voucherDateKey,
} from './vouchers.logic';
import { VoucherAttachmentsComponent } from './voucher-attachments.component';

/**
 * Manual journal vouchers (EDP-45): the school's vouchers, a form to post a balanced one on a campus, and a reversal with
 * a reason for a posted voucher. The form mirrors the server's balance and line rules before a request is sent.
 */
@Component({
  selector: 'app-vouchers-page',
  imports: [
    DataTableComponent,
    MatTableModule,
    DecimalPipe,
    LocalDatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    VoucherAttachmentsComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vouchers.page.html',
  styleUrl: './vouchers.page.css',
})
export class VouchersPage {
  private readonly accounting = inject(AccountingClient);
  private readonly vouchersClient = inject(JournalVouchersClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);
  private readonly fb = inject(FormBuilder);

  protected readonly vouchers = signal<JournalVoucherDto[]>([]);
  protected readonly accounts = signal<LedgerAccountDto[]>([]);
  protected readonly campuses = signal<CampusDto[]>([]);
  protected readonly errors = signal<string[]>([]);
  protected readonly saving = signal(false);
  protected readonly reasons = signal<Record<string, string>>({});

  /** Only active accounts without sub-accounts take an entry. */
  protected readonly postingAccounts = computed(() =>
    this.accounts().filter((a) => a.isPostingLeaf && a.isActive),
  );
  protected readonly voucherTypes = Object.values(VoucherType);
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
  protected readonly posted = JournalStatus.Posted;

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

  protected approve(voucherId: string): void {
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

  protected readonly form = this.fb.nonNullable.group({
    type: [VoucherType.Journal as VoucherType, Validators.required],
    campusId: ['', Validators.required],
    entryDate: [null as Date | null, Validators.required],
    narration: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(250)]],
    lines: this.fb.array([this.lineGroup(), this.lineGroup()]),
  });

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

  protected get lines(): FormArray {
    return this.form.controls.lines;
  }

  protected addLine(): void {
    this.lines.push(this.lineGroup());
  }

  protected removeLine(index: number): void {
    if (this.lines.length > 2) {
      this.lines.removeAt(index);
    }
  }

  /** The lines as the form holds them, so the balance is shown before a request is sent. */
  protected drafts(): VoucherLineDraft[] {
    return this.lines.controls.map((c) => {
      const v = c.getRawValue() as {
        accountId: string;
        debit: number | null;
        credit: number | null;
      };
      return {
        accountId: v.accountId,
        debit: Number(v.debit ?? 0),
        credit: Number(v.credit ?? 0),
      };
    });
  }

  protected load(): void {
    this.accounting.getAccounts(undefined).subscribe({
      next: (accounts) => this.accounts.set(accounts),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.vouchersClient.getVouchers(undefined, undefined).subscribe({
      next: (vouchers) => this.vouchers.set(vouchers),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  protected post(): void {
    this.errors.set([]);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const drafts = this.drafts();
    if (!isVoucherBalanced(drafts)) {
      this.errors.set([
        $localize`:@@vouchers.unbalanced:The debits and credits must be equal, with at least two lines, each with a debit or a credit.`,
      ]);
      return;
    }
    if (
      !drafts.every(
        (d) => hasAtMostTwoDecimals(d.debit) && hasAtMostTwoDecimals(d.credit),
      )
    ) {
      this.errors.set([
        $localize`:@@vouchers.decimals:Amounts can have at most two decimal places.`,
      ]);
      return;
    }

    const command = new PostJournalVoucherCommand({
      campusId: value.campusId,
      type: value.type,
      entryDate: value.entryDate ?? undefined,
      narration: value.narration.trim(),
      lines: drafts.map(
        (d) =>
          new JournalLineInput({
            accountId: d.accountId,
            debit: d.debit,
            credit: d.credit,
          }),
      ),
    });

    this.saving.set(true);
    this.vouchersClient.postVoucher(undefined, command).subscribe({
      next: () => {
        this.saving.set(false);
        this.form.reset({
          type: VoucherType.Journal,
          campusId: '',
          entryDate: null,
          narration: '',
        });
        this.lines.clear();
        this.lines.push(this.lineGroup());
        this.lines.push(this.lineGroup());
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected setReason(voucherId: string, reason: string): void {
    this.reasons.update((r) => ({ ...r, [voucherId]: reason }));
  }

  /** Reverses a posted voucher. The server refuses the poster's own reversal and a second reversal. */
  protected reverse(voucher: JournalVoucherDto): void {
    const reason = (this.reasons()[voucher.id] ?? '').trim();
    if (!reason) {
      this.errors.set([
        $localize`:@@vouchers.reasonRequired:Enter a reason for the reversal.`,
      ]);
      return;
    }

    this.errors.set([]);
    this.saving.set(true);
    this.vouchersClient
      .reverseVoucher(
        undefined,
        voucher.id,
        new ReverseJournalVoucherCommand({ reason }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.load();
          // The open voucher now has a reversal and a new status; reload it so the details are not stale.
          if (this.detail()?.voucher.id === voucher.id) {
            this.openById(voucher.id);
          }
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }

  private lineGroup(): FormGroup {
    return this.fb.nonNullable.group({
      accountId: ['', Validators.required],
      debit: [0 as number],
      credit: [0 as number],
    });
  }
}
