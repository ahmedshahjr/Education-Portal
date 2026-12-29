import { ChangeDetectionStrategy, Component, inject, input, linkedSignal, OnInit, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  DecideIbanChangeCommand,
  IbanChangeDto,
  IbanChangeStatus,
  ModuleCode,
  SetStaffSecureDetailsCommand,
  StaffProfileDto,
  StaffProfilesClient,
  StaffSecureField,
  UnmaskStaffSecureFieldCommand,
} from '../../web-api-client';
import { ibanStatusLabel, ibanValidator, regionalStaffIdValidator } from './staff.logic';

/**
 * A staff member's regional staff id and bank account (EDP-52): masked values with an audited reveal, the form that changes
 * them, and the bank account changes that wait for a second person. The server checks every right again.
 */
@Component({
  selector: 'app-staff-bank-account',
  imports: [CalendarDatePipe, MatButtonModule, MatFormFieldModule, MatInputModule, ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-bank-account.component.html',
  styleUrl: './staff.css',
})
export class StaffBankAccountComponent implements OnInit {
  readonly profile = input.required<StaffProfileDto>();
  /** A saved or approved value changes the profile's masked endings, so the page reloads it. */
  readonly changed = output<void>();

  private readonly client = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  protected readonly regionalStaffIdControl = new FormControl<string>('', { nonNullable: true, validators: [regionalStaffIdValidator()] });
  protected readonly ibanControl = new FormControl<string>('', { nonNullable: true, validators: [ibanValidator()] });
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

  /** Saves the regional staff id and/or asks for a new IBAN. An empty field leaves the saved value unchanged. */
  protected save(): void {
    const regionalStaffId = this.regionalStaffIdControl.value.trim();
    const iban = this.ibanControl.value.trim();
    if (this.regionalStaffIdControl.invalid || this.ibanControl.invalid) {
      this.regionalStaffIdControl.markAsTouched();
      this.ibanControl.markAsTouched();
      return;
    }
    if (regionalStaffId === '' && iban === '') {
      return;
    }
    const id = this.profile().id ?? '';
    this.client
      .setSecureDetails(
        id,
        new SetStaffSecureDetailsCommand({
          id,
          regionalStaffId: regionalStaffId === '' ? undefined : regionalStaffId,
          iban: iban === '' ? undefined : iban,
        }),
      )
      .subscribe({
        next: () => {
          this.regionalStaffIdControl.reset('');
          this.ibanControl.reset('');
          this.error.set(null);
          this.toast.success(
            iban === ''
              ? $localize`:@@staff.staffIdSaved:Staff ID saved.`
              : $localize`:@@staff.ibanRequested:Bank account change sent for approval.`,
          );
          this.loadChanges();
          this.changed.emit();
        },
        error: (err: unknown) => this.fail(err),
      });
  }

  /** Approves or rejects a pending change; the server refuses the requester's own change. */
  protected decide(change: IbanChangeDto, approve: boolean): void {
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
