import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { NonTeachingDepartment, ShiftRoster, StaffProfileDto, StaffProfilesClient, StaffTrack } from '../../web-api-client';
import { contractLabel, departmentLabel, shiftLabel, trackLabel } from './staff.logic';

/**
 * One staff member's profile (HR & Payroll module, EDP-52): the contract, and the fields of their track only. Another school's
 * profile is not found, and a campus the user may not see is refused, both by the server.
 */
@Component({
  selector: 'app-staff-profile-page',
  imports: [CalendarDatePipe, MatCardModule, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-profile.page.html',
  styleUrl: './staff.css',
})
export class StaffProfilePage implements OnInit {
  private readonly client = inject(StaffProfilesClient);
  private readonly route = inject(ActivatedRoute);

  protected readonly profile = signal<StaffProfileDto | null>(null);
  protected readonly heading = computed(() => {
    const p = this.profile();
    return p ? `${p.firstName} ${p.lastName}` : '';
  });
  protected readonly code = computed(() => this.profile()?.employeeCode ?? '');
  protected readonly loadError = signal<string | null>(null);
  protected readonly teaching = StaffTrack.Teaching;
  protected readonly trackLabel = trackLabel;
  protected readonly contractLabel = contractLabel;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.client.getStaffProfile(id).subscribe({
      next: (profile) => this.profile.set(profile),
      error: (err: unknown) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** The generated DTO types the enum fields as client classes; the values are the enum names. */
  protected department(value: unknown): string {
    return value ? departmentLabel(value as NonTeachingDepartment) : '';
  }

  protected shift(value: unknown): string {
    return value ? shiftLabel(value as ShiftRoster) : '';
  }
}
