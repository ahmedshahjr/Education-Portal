import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  AccessRight,
  ModuleCode,
  NonTeachingDepartment,
  StaffComplianceStatus,
  StaffContractType,
  StaffEmploymentStatus,
  StaffProfileListItemDto,
  StaffProfilesClient,
  StaffTrack,
  API_BASE_URL,
} from '../../web-api-client';
import { complianceLabel, contractLabel, departmentLabel, employmentStatusLabel, staffPhotoUrl, subjectLabel, trackLabel } from './staff.logic';
import { filterStaff, initials, NO_STAFF_FILTERS, StaffFilters } from './staff-directory.logic';

/** A row of the staff directory table. */
interface StaffRow {
  readonly id: string;
  readonly personId: string;
  readonly campusId: string;
  readonly code: string;
  readonly name: string;
  readonly initials: string;
  readonly photoUrl: string | null;
  readonly phone: string;
  readonly track: string;
  readonly isTeaching: boolean;
  readonly campus: string;
  readonly contract: string;
  readonly detail: string;
  readonly compliance: string;
  readonly complianceTone: BadgeTone;
  readonly status: string;
  readonly statusTone: BadgeTone;
  readonly exited: boolean;
}

const COMPLIANCE_TONES: Record<StaffComplianceStatus, BadgeTone> = {
  [StaffComplianceStatus.NotRecorded]: 'primary',
  [StaffComplianceStatus.Compliant]: 'success',
  [StaffComplianceStatus.ExpiringSoon]: 'warning',
  [StaffComplianceStatus.Pending]: 'warning',
  [StaffComplianceStatus.NonCompliant]: 'error',
};

const STATUS_TONES: Record<StaffEmploymentStatus, BadgeTone> = {
  [StaffEmploymentStatus.Active]: 'success',
  [StaffEmploymentStatus.OnLeave]: 'warning',
  [StaffEmploymentStatus.Exited]: 'error',
};

/**
 * The staff directory (HR & Payroll module, EDP-52): the school's teachers and other staff, with their track, campus and
 * contract, compliance and status. Staff filter the list, open a profile or start an exit. The server decides which campuses the user may see.
 */
@Component({
  selector: 'app-staff-directory-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent, StatusBadgeComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-directory.page.html',
  styleUrl: './staff.css',
})
export class StaffDirectoryPage implements OnInit {
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';
  private readonly client = inject(StaffProfilesClient);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly tracks = [StaffTrack.Teaching, StaffTrack.NonTeaching];
  protected readonly trackLabel = trackLabel;
  protected readonly track = signal<StaffTrack | null>(null);
  protected readonly staff = signal<readonly StaffProfileListItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  private readonly rights = inject(RightsService);

  protected readonly departments = Object.values(NonTeachingDepartment);
  protected readonly contracts = Object.values(StaffContractType);
  protected readonly statuses = Object.values(StaffEmploymentStatus);
  protected readonly compliances = Object.values(StaffComplianceStatus);
  protected readonly departmentLabel = departmentLabel;
  protected readonly contractLabel = contractLabel;
  protected readonly statusLabel = employmentStatusLabel;
  protected readonly complianceLabel = complianceLabel;
  protected readonly filters = signal<StaffFilters>(NO_STAFF_FILTERS);

  /** The campuses that have staff in the loaded list. */
  protected readonly campuses = computed(() => [...new Map(this.staff().map((s) => [s.campusId, s.campusName])).entries()]);

  protected readonly rows = computed<readonly StaffRow[]>(() =>
    filterStaff(this.staff(), this.filters()).map((s) => ({
      id: s.id,
      personId: s.personId,
      campusId: s.campusId,
      code: s.employeeCode,
      name: `${s.firstName} ${s.lastName}`,
      initials: initials(s.firstName, s.lastName),
      photoUrl: staffPhotoUrl(this.baseUrl, s.id, s.photoVersion),
      phone: s.phone ?? '',
      track: trackLabel(s.track),
      isTeaching: s.track === StaffTrack.Teaching,
      campus: s.campusName,
      contract: contractLabel(s.contractType),
      detail: this.detailOf(s),
      compliance: complianceLabel(s.compliance),
      complianceTone: COMPLIANCE_TONES[s.compliance],
      status: employmentStatusLabel(s.status),
      statusTone: STATUS_TONES[s.status],
      exited: s.status === StaffEmploymentStatus.Exited,
    })),
  );

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<StaffRow>>>('nameCell');
  private readonly trackCell = viewChild.required<TemplateRef<DataTableCellContext<StaffRow>>>('trackCell');
  private readonly complianceCell = viewChild.required<TemplateRef<DataTableCellContext<StaffRow>>>('complianceCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<StaffRow>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<StaffRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<StaffRow>[]>(() => [
    { key: 'code', header: $localize`:@@staff.colCode:Employee code`, valueFn: (r) => r.code },
    // The phone is part of the searched text, so staff can be found by it.
    { key: 'name', header: $localize`:@@staff.colName:Name`, valueFn: (r) => `${r.name} ${r.phone}`, cell: this.nameCell() },
    { key: 'track', header: $localize`:@@staff.colTrack:Track`, valueFn: (r) => r.track, cell: this.trackCell() },
    { key: 'campus', header: $localize`:@@staff.colCampus:Campus`, valueFn: (r) => r.campus },
    { key: 'detail', header: $localize`:@@staff.colDepartmentSubjects:Department / Subjects`, valueFn: (r) => r.detail },
    { key: 'contract', header: $localize`:@@staff.colContract:Contract`, valueFn: (r) => r.contract },
    { key: 'compliance', header: $localize`:@@staff.colCompliance:Compliance`, valueFn: (r) => r.compliance, cell: this.complianceCell() },
    { key: 'status', header: $localize`:@@staff.colStatus:Status`, valueFn: (r) => r.status, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@staff.colActions:Actions`, valueFn: () => '', cell: this.actionsCell(), sortable: false },
  ]);

  protected canEdit(): boolean {
    return this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);
  }

  protected canStartExit(): boolean {
    return this.rights.can(ModuleCode.HrPayroll, AccessRight.Create);
  }

  protected filterBy(change: Partial<StaffFilters>): void {
    this.filters.update((current) => ({ ...current, ...change }));
  }

  /** A teacher's subjects (with their weekly periods), or the non-teaching department. */
  private detailOf(s: StaffProfileListItemDto): string {
    if (s.track !== StaffTrack.Teaching) {
      // NSwag types the nullable department as a generated class; the value on the wire is the enum's name.
      return s.department ? departmentLabel(s.department as unknown as NonTeachingDepartment) : '';
    }
    const subjects = (s.subjectSpecialisations ?? []).map(subjectLabel).join(', ');
    const periods = $localize`:@@staff.detailPeriods:${s.maxWeeklyPeriods ?? 0}:periods: periods a week`;
    return subjects ? `${subjects} · ${periods}` : periods;
  }

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.client.getStaffProfiles(this.track() ?? undefined, this.route.snapshot.queryParamMap.get('campusId') ?? undefined).subscribe({
      next: (list) => this.staff.set(list),
      error: (err: unknown) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  chooseTrack(track: StaffTrack | null): void {
    this.track.set(track);
    this.load();
  }

  protected open(row: StaffRow): void {
    void this.router.navigate(['/staff', row.id]);
  }

  protected onboard(): void {
    void this.router.navigate(['/staff/onboard']);
  }

  protected view(event: Event, row: StaffRow): void {
    event.stopPropagation();
    this.open(row);
  }

  protected edit(event: Event, row: StaffRow): void {
    event.stopPropagation();
    void this.router.navigate(['/staff', row.id, 'edit']);
  }

  protected startExit(event: Event, row: StaffRow): void {
    event.stopPropagation();
    void this.router.navigate(['/exit-clearances'], { queryParams: { staffId: row.personId, campusId: row.campusId } });
  }
}
