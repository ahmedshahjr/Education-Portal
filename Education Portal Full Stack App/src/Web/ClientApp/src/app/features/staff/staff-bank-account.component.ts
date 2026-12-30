import { ChangeDetectionStrategy, Component, inject, input, linkedSignal, OnInit, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import {
  AccessRight,
  DecideIbanChangeCommand,
  IbanChangeDto,
  IbanChangeStatus,
  ModuleCode,
  StaffProfileDto,
  StaffProfilesClient,
  StaffSecureField,
  UnmaskStaffSecureFieldCommand,
} from '../../web-api-client';
import { StaffSecureDetailsData, StaffSecureDetailsDialog } from './staff-secure-details.dialog';
import { ibanStatusLabel } from './staff.logic';

/**
 * A staff member's regional staff id and bank account (EDP-52): masked values with an audited reveal, the dialog that changes
 * them, and the bank account changes that wait for a second person. The server checks every right again.
 */
@Component({
  selector: 'app-staff-bank-account',
  imports: [CalendarDatePipe, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-bank-account.component.html',
  styleUrl: './staff.css',
})
export class StaffBankAccountComponent implements OnInit {
  readonly profile = input.required<StaffProfileDto>();
  /** A saved or approved value changes the profile's masked endings, so the page reloads it. */
  readonly changed = output<void>();

  private readonly client = inject(StaffProfilesClient);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly rights = inject(RightsService);

  protected readonly error = signal<string | null>(null);
  protected readonly changes = signal<IbanChangeDto[]>([]);
  /** The revealed values are dropped as soon as the profile is loaded again. */
  protected readonly revealedStaffId = linkedSignal<StaffProfileDto, string | null>({ source: this.profile, computation: () => null });
  protected readonly revealedIban = linkedSignal<StaffProfileDto, string | null>({ source: this.profile, computation: () => null });
  protected readonly pending = IbanChangeStatus.Pending;
  protected readonly statusLabel = ibanStatusLabel;
  protected readonly staffIdField = StaffSecureField.RegionalStaffId;
  protected readonly ibanField = StaffSecureField.Iban;
  protected readonly canEdit = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);
  protected readonly canDecide = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve);
  protected readonly canUnmask = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Unmask);

  ngOnInit(): void {
    this.loadChanges();
  }

  /** Opens the form that saves the staff id and asks for a new bank account. */
  protected change(): void {
    const data: StaffSecureDetailsData = { staffId: this.profile().id ?? '' };
    this.dialog
      .open(StaffSecureDetailsDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadChanges();
          this.changed.emit();
        }
      });
  }

  /** Asks first: a decision can't be taken back, and an approved account is the one the salary is paid to. */
  protected confirmDecision(change: IbanChangeDto, approve: boolean): void {
    this.confirmation
      .ask({
        kind: approve ? 'question' : 'warning',
        title: approve ? $localize`:@@staff.ibanApproveTitle:Approve this bank account?` : $localize`:@@staff.ibanRejectTitle:Reject this bank account?`,
        item: `•••• ${change.ibanLast4}`,
        message: approve
          ? $localize`:@@staff.ibanApproveMessage:The salary is paid to this account from now on.`
          : $localize`:@@staff.ibanRejectMessage:The present account stays. A new change has to be sent to replace it.`,
        confirmLabel: approve ? $localize`:@@staff.ibanApprove:Approve` : $localize`:@@staff.ibanReject:Reject`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.decide(change, approve);
        }
      });
  }

  /** Approves or rejects a pending change; the server refuses the requester's own change. */
  private decide(change: IbanChangeDto, approve: boolean): void {
    if (!change.id) {
      return;
    }
    this.client.decideIbanChange(change.id, new DecideIbanChangeCommand({ changeId: change.id, approve })).subscribe({
      next: () => {
        this.error.set(null);
        this.loadChanges();
        this.changed.emit();
      },
      error: (err: unknown) => this.fail(err),
    });
  }

  /** Reveals one value. The server records who saw it. */
  protected reveal(field: StaffSecureField): void {
    const id = this.profile().id ?? '';
    this.client.unmask(id, new UnmaskStaffSecureFieldCommand({ id, field })).subscribe({
      next: (value) => (field === StaffSecureField.Iban ? this.revealedIban : this.revealedStaffId).set(value),
      error: (err: unknown) => this.fail(err),
    });
  }

  private loadChanges(): void {
    this.client.getIbanChanges(this.profile().id ?? '').subscribe({
      next: (changes) => this.changes.set(changes),
      error: (err: unknown) => this.fail(err),
    });
  }

  private fail(err: unknown): void {
    this.error.set(problemMessages(err)[0] ?? '');
  }
}
