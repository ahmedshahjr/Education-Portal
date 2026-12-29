import { DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, Validators } from '@angular/forms';
import { ClassLevel, NonTeachingDepartment, ShiftRoster, StaffContractType, StaffTrack, TeachingSubject } from '../../web-api-client';
import {
  adultOnValidator,
  departmentForApi,
  requiredOnTrack,
  STAFF_BIOMETRIC_PIN_MAX_LENGTH,
  STAFF_BIOMETRIC_PIN_PATTERN,
  STAFF_CERTIFICATIONS_MAX_LENGTH,
  shiftForApi,
  STAFF_DESIGNATION_MAX_LENGTH,
  STAFF_QUALIFICATION_MAX_LENGTH,
  weeklyPeriodsValidator,
} from './staff.logic';

/**
 * The employment fields that onboarding and editing a staff profile share (the server's IStaffEmploymentFields), with the
 * server's rules. Changing the track clears the other track's fields.
 */
export function createEmploymentForm(fb: FormBuilder, destroyRef: DestroyRef, today: Date) {
  const form = fb.group({
    track: [StaffTrack.Teaching as StaffTrack, Validators.required],
    contractType: [StaffContractType.Permanent as StaffContractType, Validators.required],
    dateOfBirth: [null as Date | null, [Validators.required, adultOnValidator(today)]],
    joiningDate: [new Date() as Date | null, Validators.required],
    highestQualification: ['', [requiredOnTrack(StaffTrack.Teaching), Validators.maxLength(STAFF_QUALIFICATION_MAX_LENGTH)]],
    maxWeeklyPeriods: [null as number | null, [weeklyPeriodsValidator()]],
    substituteEligible: [false],
    eligibleGradeLevels: [[] as ClassLevel[]],
    subjectSpecialisations: [[] as TeachingSubject[]],
    department: [null as NonTeachingDepartment | null, [requiredOnTrack(StaffTrack.NonTeaching)]],
    designation: ['', [requiredOnTrack(StaffTrack.NonTeaching), Validators.maxLength(STAFF_DESIGNATION_MAX_LENGTH)]],
    shiftRoster: [null as ShiftRoster | null, [requiredOnTrack(StaffTrack.NonTeaching)]],
    biometricPin: ['', [Validators.maxLength(STAFF_BIOMETRIC_PIN_MAX_LENGTH), Validators.pattern(STAFF_BIOMETRIC_PIN_PATTERN)]],
    certifications: ['', Validators.maxLength(STAFF_CERTIFICATIONS_MAX_LENGTH)],
  });

  form.controls.track.valueChanges.pipe(takeUntilDestroyed(destroyRef)).subscribe((track) => {
    if (track === StaffTrack.Teaching) {
      form.patchValue({ department: null, designation: '', shiftRoster: null }, { emitEvent: false });
    } else {
      form.patchValue({ highestQualification: '', maxWeeklyPeriods: null, substituteEligible: false, eligibleGradeLevels: [], subjectSpecialisations: [], certifications: '' }, { emitEvent: false });
    }
    for (const name of ['highestQualification', 'maxWeeklyPeriods', 'department', 'designation', 'shiftRoster'] as const) {
      form.controls[name].updateValueAndValidity();
    }
  });

  return form;
}

export type EmploymentForm = ReturnType<typeof createEmploymentForm>;

/** The request fields of the form: only the chosen track's fields are sent. */
export function employmentRequest(form: EmploymentForm) {
  const value = form.getRawValue();
  const track = value.track ?? StaffTrack.Teaching;
  const teaching = track === StaffTrack.Teaching;
  return {
    track,
    contractType: value.contractType ?? StaffContractType.Permanent,
    dateOfBirth: value.dateOfBirth ?? undefined,
    joiningDate: value.joiningDate ?? undefined,
    highestQualification: teaching ? value.highestQualification?.trim() : undefined,
    maxWeeklyPeriods: teaching ? (value.maxWeeklyPeriods ?? undefined) : undefined,
    substituteEligible: teaching ? (value.substituteEligible ?? false) : undefined,
    eligibleGradeLevels: teaching ? (value.eligibleGradeLevels ?? []) : undefined,
    subjectSpecialisations: teaching ? (value.subjectSpecialisations ?? []) : undefined,
    department: teaching ? undefined : departmentForApi(value.department),
    designation: teaching ? undefined : value.designation?.trim(),
    shiftRoster: teaching ? undefined : shiftForApi(value.shiftRoster),
    biometricPin: value.biometricPin?.trim() || undefined,
    certifications: teaching ? value.certifications?.trim() || undefined : undefined,
  };
}
