import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ClearanceStanding,
  ClearanceStatus,
  ClearanceType,
  ModuleCode,
  RecordStaffClearanceCommand,
  StaffClearanceDto,
  StaffClearancesClient,
  UpdateStaffClearanceStatusCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';

export const CLEARANCE_TYPES: readonly ClearanceType[] = [
  ClearanceType.DrivingLicence,
  ClearanceType.PoliceClearance,
  ClearanceType.GoodConductCertificate,
  ClearanceType.TeachingPermit,
];

/** Statuses a user can set. Verifying also needs the Approve right, so the list is built per user. */
const STATUS_CHOICES: readonly ClearanceStatus[] = [ClearanceStatus.Pending, ClearanceStatus.Verified, ClearanceStatus.Failed];

/** The day a date-only value falls on, as yyyy-mm-dd, in UTC (the same day the server compares with). */
const dayKey = (date: Date): string => date.toISOString().slice(0, 10);

/**
 * The staff clearances of one campus (HR & Payroll, EDP-53): each licence or certificate with its standing today, a form to
 * record a clearance, and an update of a clearance's status. The server decides what the user may change; the page only
 * follows the user's rights so that it does not offer what the server would refuse.
 */
@Component({
  selector: 'app-staff-clearances-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, CalendarDatePipe],
  templateUrl: './staff-clearances.page.html',
  styleUrl: './staff-clearances.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffClearancesPage {
  private readonly clearanceApi = inject(StaffClearancesClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly types = CLEARANCE_TYPES;
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly clearances = signal<readonly StaffClearanceDto[]>([]);
  protected readonly selected = signal<StaffClearanceDto | null>(null);
  protected readonly busy = signal(false);
  protected readonly canRecord = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  protected readonly statusChoices = computed(() =>
    this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve)
      ? STATUS_CHOICES
      : STATUS_CHOICES.filter((status) => status !== ClearanceStatus.Verified),
  );

  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
    type: ['' as ClearanceType | ''],
  });

  protected readonly form = this.fb.nonNullable.group({
    staffId: ['', [Validators.required]],
    type: [ClearanceType.DrivingLicence as ClearanceType, [Validators.required]],
  });

  protected readonly update = this.fb.nonNullable.group({
    status: [ClearanceStatus.Pending as ClearanceStatus, [Validators.required]],
    expiry: [''],
  });

  constructor() {
    this.campuses.getCampuses().subscribe({
      next: (list) => {
        this.campusList.set(list);
        if (list.length > 0 && !this.view.controls.campusId.value) {
          this.view.controls.campusId.setValue(list[0].id);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
    this.people.getUserDetails(undefined).subscribe({
      next: (list) => this.staffList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
    this.view.valueChanges.subscribe(() => this.load());
    this.load();
  }

  /** True when a verified clearance has no expiry date after today: the same rule the server applies. */
  protected get expiryMissing(): boolean {
    const { status, expiry } = this.update.getRawValue();
    return status === ClearanceStatus.Verified && (!expiry || expiry <= dayKey(new Date()));
  }

  protected load(): void {
    const { campusId, type } = this.view.getRawValue();
    if (!campusId) {
      this.clearances.set([]);
      return;
    }
    this.clearanceApi.getClearances(undefined, campusId, type || undefined, undefined).subscribe({
      next: (rows) => this.clearances.set(rows),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected select(row: StaffClearanceDto): void {
    this.selected.set(row);
    this.update.setValue({
      status: row.status,
      expiry: row.expiryDate ? dayKey(row.expiryDate) : '',
    });
  }

  protected typeLabel(type: ClearanceType): string {
    switch (type) {
      case ClearanceType.DrivingLicence:
        return $localize`:@@staffClearances.type.drivingLicence:Driving licence`;
      case ClearanceType.PoliceClearance:
        return $localize`:@@staffClearances.type.policeClearance:Police clearance`;
      case ClearanceType.GoodConductCertificate:
        return $localize`:@@staffClearances.type.goodConduct:Good conduct certificate`;
      case ClearanceType.TeachingPermit:
        return $localize`:@@staffClearances.type.teachingPermit:Teaching permit`;
    }
  }

  protected statusLabel(status: ClearanceStatus): string {
    switch (status) {
      case ClearanceStatus.Pending:
        return $localize`:@@staffClearances.status.pending:Pending`;
      case ClearanceStatus.Verified:
        return $localize`:@@staffClearances.status.verified:Verified`;
      case ClearanceStatus.Failed:
        return $localize`:@@staffClearances.status.failed:Failed`;
    }
  }

  protected standingLabel(standing: ClearanceStanding): string {
    switch (standing) {
      case ClearanceStanding.Pending:
        return $localize`:@@staffClearances.standing.pending:Pending`;
      case ClearanceStanding.Verified:
        return $localize`:@@staffClearances.standing.verified:Verified`;
      case ClearanceStanding.ExpiringSoon:
        return $localize`:@@staffClearances.standing.expiringSoon:Expiring soon`;
      case ClearanceStanding.Expired:
        return $localize`:@@staffClearances.standing.expired:Expired`;
      case ClearanceStanding.Failed:
        return $localize`:@@staffClearances.standing.failed:Failed`;
    }
  }

  protected record(): void {
    if (this.form.invalid || this.view.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const { campusId } = this.view.getRawValue();
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.clearanceApi
      .recordClearance(undefined, new RecordStaffClearanceCommand({ staffId: value.staffId, campusId, type: value.type }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.form.reset({ staffId: '', type: ClearanceType.DrivingLicence });
          this.toast.success($localize`:@@staffClearances.recorded:Clearance recorded.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected save(): void {
    const row = this.selected();
    if (!row || this.update.invalid || this.expiryMissing || this.busy()) {
      this.update.markAllAsTouched();
      return;
    }
    const { status, expiry } = this.update.getRawValue();
    this.busy.set(true);
    this.clearanceApi
      .updateStatus(row.id, undefined, new UpdateStaffClearanceStatusCommand({
        status,
        expiryDate: expiry ? new Date(expiry) : undefined,
      }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.selected.set(null);
          this.toast.success($localize`:@@staffClearances.updated:Clearance updated.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }
}
