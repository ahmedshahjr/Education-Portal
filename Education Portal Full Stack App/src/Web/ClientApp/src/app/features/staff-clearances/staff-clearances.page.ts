import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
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
  NonTeachingDepartment,
  StaffClearanceDto,
  StaffClearanceHistoryDto,
  StaffClearancesClient,
  StaffTrack,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { clearanceStandingLabel, clearanceStatusLabel, clearanceTypeLabel, departmentLabel, trackLabel } from '../staff/staff.logic';
import { StaffClearanceRecordData, StaffClearanceRecordDialog } from './staff-clearance-record.dialog';
import { StaffClearanceStatusData, StaffClearanceStatusDialog } from './staff-clearance-status.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * The staff clearances of one campus (HR & Payroll, EDP-53): each licence or certificate with its standing today. Recording
 * a clearance and updating its status open in a dialog. The server decides what the user may change; the page only
 * follows the user's rights so that it does not offer what the server would refuse.
 */
@Component({
  selector: 'app-staff-clearances-page',
  imports: [DataTableComponent, EmptyStateComponent, MatTableModule, ReactiveFormsModule, MatButtonModule, AppIconComponent, MatCardModule, MatFormFieldModule, MatSelectModule, CalendarDatePipe, LocalDatePipe, StatusBadgeComponent,
    CreateFabComponent,],
  templateUrl: './staff-clearances.page.html',
  styleUrl: './staff-clearances.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StaffClearancesPage {
  protected readonly fabModule = ModuleCode.HrPayroll;
  private readonly clearanceApi = inject(StaffClearancesClient);
  private readonly campuses = inject(CampusesClient);
  private readonly people = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);

  protected readonly removedStaff = $localize`:@@staffClearances.removedStaff:Removed staff member`;
  protected readonly historyOf = signal<StaffClearanceDto | null>(null);
  protected readonly history = signal<readonly StaffClearanceHistoryDto[]>([]);
  protected readonly campusName = computed(() => new Map(this.campusList().map((c) => [c.id, c.name])));
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly staffList = signal<readonly UserDetailsDto[]>([]);
  protected readonly clearances = signal<readonly StaffClearanceDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly canRecord = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit));
  protected readonly canVerify = computed(() => this.canEdit() && this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve));

  protected readonly view = this.fb.nonNullable.group({
    campusId: ['', [Validators.required]],
  });

  private readonly staffCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('staffCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('statusCell');
  private readonly expiryCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('expiryCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<StaffClearanceDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<StaffClearanceDto>[]>(() => [
    { key: 'code', header: $localize`:@@staffClearances.col.code:Employee code`, valueFn: (r) => r.employeeCode },
    { key: 'staff', header: $localize`:@@staffClearances.col.staff:Staff member`, valueFn: (r) => r.staffName || this.removedStaff, cell: this.staffCell() },
    { key: 'campus', header: $localize`:@@staffClearances.col.campus:Campus`, valueFn: (r) => this.campusName().get(r.campusId) ?? '' },
    { key: 'track', filter: true, header: $localize`:@@staffClearances.col.track:Track / Department`, valueFn: (r) => this.trackText(r) },
    { key: 'type', filter: true, header: $localize`:@@staffClearances.col.type:Clearance`, valueFn: (r) => clearanceTypeLabel(r.type) },
    { key: 'status', filter: true, header: $localize`:@@staffClearances.col.status:Status`, valueFn: (r) => clearanceStandingLabel(r.standing), cell: this.statusCell() },
    { key: 'expiry', header: $localize`:@@staffClearances.col.expiry:Expiry`, valueFn: (r) => r.expiryDate?.toISOString() ?? '', cell: this.expiryCell() },
    { key: 'actions', header: $localize`:@@staffClearances.col.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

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
    this.view.valueChanges.subscribe(() => {
      this.historyOf.set(null);
      this.load();
    });
    this.load();
  }

  protected load(): void {
    const { campusId } = this.view.getRawValue();
    if (!campusId) {
      this.clearances.set([]);
      this.loading.set(false);
      this.loadError.set(null);
      return;
    }
    this.loading.set(true);
    this.loadError.set(null);
    this.clearanceApi.getClearances(undefined, campusId, undefined, undefined).subscribe({
      next: (rows) => {
        this.clearances.set(rows);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessages(error)[0]);
        this.toast.error(error);
      },
    });
  }

  protected record(): void {
    const data: StaffClearanceRecordData = { campusId: this.view.controls.campusId.value, staff: this.staffList() };
    this.loadAfter(this.dialog.open<StaffClearanceRecordDialog, StaffClearanceRecordData, boolean>(StaffClearanceRecordDialog, { ...FORM_DIALOG, data }));
  }

  /** Opens the status dialog of a clearance. `status` is where it starts: Verify starts with Verified. */
  protected update(clearance: StaffClearanceDto, status: ClearanceStatus = clearance.status): void {
    const data: StaffClearanceStatusData = { clearance, staffName: clearance.staffName || this.removedStaff, status, canVerify: this.canVerify() };
    this.loadAfter(this.dialog.open<StaffClearanceStatusDialog, StaffClearanceStatusData, boolean>(StaffClearanceStatusDialog, { ...FORM_DIALOG, data }));
  }

  protected verify(row: StaffClearanceDto): void {
    this.update(row, ClearanceStatus.Verified);
  }

  protected updateLabel(row: StaffClearanceDto): string {
    const name = row.staffName || this.removedStaff;
    const clearance = clearanceTypeLabel(row.type);
    return $localize`:@@staffClearances.updateLabel:Update ${clearance}:clearance: of ${name}:name:`;
  }

  protected showHistory(row: StaffClearanceDto): void {
    this.historyOf.set(row);
    this.history.set([]);
    this.clearanceApi.getClearanceHistory(row.id, undefined).subscribe({
      next: (entries) => this.history.set(entries),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The teaching track, or the non-teaching department; empty for a person without a staff profile. */
  protected trackText(row: StaffClearanceDto): string {
    // NSwag types nullable enums as generated classes; the values on the wire are the enums' names.
    const track = row.track as unknown as StaffTrack | undefined;
    const department = row.department as unknown as NonTeachingDepartment | undefined;
    if (!track) {
      return '';
    }
    return department ? `${trackLabel(track)} / ${departmentLabel(department)}` : trackLabel(track);
  }

  protected standingTone(standing: ClearanceStanding): BadgeTone {
    switch (standing) {
      case ClearanceStanding.Verified:
        return 'success';
      case ClearanceStanding.ExpiringSoon:
        return 'warning';
      case ClearanceStanding.Pending:
        return 'primary';
      default:
        return 'error';
    }
  }

  protected typeLabel(type: ClearanceType): string {
    return clearanceTypeLabel(type);
  }

  protected statusLabel(status: ClearanceStatus): string {
    return clearanceStatusLabel(status);
  }

  protected standingLabel(standing: ClearanceStanding): string {
    return clearanceStandingLabel(standing);
  }

  private loadAfter(dialog: MatDialogRef<unknown, boolean>): void {
    dialog.afterClosed().subscribe((saved) => {
      if (saved) {
        this.load();
      }
    });
  }
}
