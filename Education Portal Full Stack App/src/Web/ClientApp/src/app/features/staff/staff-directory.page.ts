import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatSelectModule } from '@angular/material/select';
import { MatFormFieldModule } from '@angular/material/form-field';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { Department, NonTeachingDepartment, StaffProfileListItemDto, StaffProfilesClient, StaffTrack } from '../../web-api-client';
import { contractLabel, departmentLabel, trackLabel } from './staff.logic';

/** A row of the staff directory table. */
interface StaffRow {
  readonly id: string;
  readonly code: string;
  readonly name: string;
  readonly track: string;
  readonly campus: string;
  readonly contract: string;
  readonly detail: string;
}

/**
 * The staff directory (HR & Payroll module, EDP-52): the school's teachers and other staff, with their track, campus and
 * contract. Staff filter by track and open a profile. The server decides which campuses the user may see.
 */
@Component({
  selector: 'app-staff-directory-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-directory.page.html',
  styleUrl: './staff.css',
})
export class StaffDirectoryPage implements OnInit {
  private readonly client = inject(StaffProfilesClient);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly tracks = [StaffTrack.Teaching, StaffTrack.NonTeaching];
  protected readonly trackLabel = trackLabel;
  protected readonly track = signal<StaffTrack | null>(null);
  protected readonly staff = signal<readonly StaffProfileListItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly StaffRow[]>(() =>
    this.staff().map((s) => ({
      id: s.id,
      code: s.employeeCode,
      name: `${s.firstName} ${s.lastName}`,
      track: trackLabel(s.track),
      campus: s.campusName,
      contract: contractLabel(s.contractType),
      detail: s.track === StaffTrack.Teaching
        ? $localize`:@@staff.detailPeriods:${s.maxWeeklyPeriods ?? 0}:periods: periods a week`
        : this.departmentText(s.department),
    })),
  );

  protected readonly columns: DataTableColumn<StaffRow>[] = [
    { key: 'code', header: $localize`:@@staff.colCode:Employee code`, valueFn: (r) => r.code },
    { key: 'name', header: $localize`:@@staff.colName:Name`, valueFn: (r) => r.name },
    { key: 'track', header: $localize`:@@staff.colTrack:Track`, valueFn: (r) => r.track },
    { key: 'campus', header: $localize`:@@staff.colCampus:Campus`, valueFn: (r) => r.campus },
    { key: 'contract', header: $localize`:@@staff.colContract:Contract`, valueFn: (r) => r.contract },
    { key: 'detail', header: $localize`:@@staff.colDetail:Subjects and load`, valueFn: (r) => r.detail },
  ];

  /** The generated DTO types the department as the client's class (see `departmentForApi`); the value is the enum's name. */
  private departmentText(department: Department | undefined): string {
    return department ? departmentLabel(department as unknown as NonTeachingDepartment) : '';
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
}
