import { ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { NonTeachingDepartment, ShiftRoster, StaffProfileDto, StaffProfilesClient, UpdateStaffProfileCommand } from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { StaffEmploymentFieldsComponent } from './staff-employment-fields.component';
import { createEmploymentForm, employmentRequest } from './staff-employment-form';

/**
 * Edits a staff member's contract, dates and track fields (EDP-52). The person, campus, employee code and track stay as
 * they are. The server checks every rule again.
 */
@Component({
  selector: 'app-staff-edit-page',
  imports: [ReactiveFormsModule, FormPageComponent, StaffEmploymentFieldsComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-edit.page.html',
})
export class StaffEditPage implements OnInit, HasUnsavedChanges {
  private readonly staff = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  readonly employment = createEmploymentForm(inject(FormBuilder), inject(DestroyRef), new Date());
  protected readonly profile = signal<StaffProfileDto | null>(null);
  protected readonly subtitle = computed(() => {
    const p = this.profile();
    return p ? `${p.firstName} ${p.lastName} · ${p.employeeCode} · ${p.campusName}` : '';
  });
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@staff.directoryTitle:Staff`, route: '/staff' },
    { label: $localize`:@@staff.editTitle:Edit staff profile` },
  ];
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  ngOnInit(): void {
    this.staff.getStaffProfile(this.id).subscribe({
      next: (profile) => this.fill(profile),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.employment.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/staff', this.id]);
  }

  private fill(p: StaffProfileDto): void {
    // The track is set first: changing it clears the other track's fields.
    this.employment.controls.track.setValue(p.track);
    this.employment.patchValue({
      contractType: p.contractType,
      dateOfBirth: fromApiDate(p.dateOfBirth),
      joiningDate: fromApiDate(p.joiningDate),
      highestQualification: p.highestQualification ?? '',
      maxWeeklyPeriods: p.maxWeeklyPeriods ?? null,
      substituteEligible: p.substituteEligible ?? false,
      eligibleGradeLevels: [...(p.eligibleGradeLevels ?? [])],
      biometricPin: p.biometricPin ?? '',
      certifications: p.certifications ?? '',
      subjectSpecialisations: [...(p.subjectSpecialisations ?? [])],
      // NSwag types nullable enums as generated classes; the values on the wire are the enums' names.
      department: (p.department as unknown as NonTeachingDepartment | undefined) ?? null,
      designation: p.designation ?? '',
      shiftRoster: (p.shiftRoster as unknown as ShiftRoster | undefined) ?? null,
    });
    this.profile.set(p);
  }

  save(): void {
    if (this.busy() || !this.profile() || !readyToSave(this.employment, this.host)) {
      return;
    }

    this.busy.set(true);
    this.errors.set([]);
    this.staff.updateStaffProfile(this.id, new UpdateStaffProfileCommand({ id: this.id, ...employmentRequest(this.employment) })).subscribe({
      next: () => {
        this.employment.markAsPristine();
        this.toast.success($localize`:@@staff.updated:Staff profile saved.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }
}
