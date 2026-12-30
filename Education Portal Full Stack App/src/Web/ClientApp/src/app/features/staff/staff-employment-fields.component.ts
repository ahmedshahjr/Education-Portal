import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { classLevelLabel } from '../school-page/school-page.labels';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { ClassLevel, NonTeachingDepartment, ShiftRoster, StaffContractType, StaffTrack, TeachingSubject } from '../../web-api-client';
import { EmploymentForm } from './staff-employment-form';
import {
  contractLabel,
  departmentLabel,
  shiftLabel,
  STAFF_BIOMETRIC_PIN_MAX_LENGTH,
  STAFF_CERTIFICATIONS_MAX_LENGTH,
  STAFF_DESIGNATION_MAX_LENGTH,
  STAFF_QUALIFICATION_MAX_LENGTH,
  subjectLabel,
} from './staff.logic';

/** The fields of a staff member's employment: contract, dates and the fields of the chosen track (EDP-52). */
@Component({
  selector: 'app-staff-employment-fields',
  imports: [ReactiveFormsModule, MatCheckboxModule, MatDatepickerModule, FormSectionComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-employment-fields.component.html',
})
export class StaffEmploymentFieldsComponent {
  readonly form = input.required<EmploymentForm>();

  /** The chosen track. An input, so this view re-renders when the page changes it. */
  readonly track = input.required<StaffTrack | null>();

  protected readonly teachingTrack = StaffTrack.Teaching;
  protected readonly nonTeachingTrack = StaffTrack.NonTeaching;
  protected readonly contracts = Object.values(StaffContractType);
  protected readonly departments = Object.values(NonTeachingDepartment);
  protected readonly shifts = Object.values(ShiftRoster);
  protected readonly gradeLevels = Object.values(ClassLevel);
  protected readonly subjects = Object.values(TeachingSubject);
  protected readonly subjectName = subjectLabel;
  protected readonly gradeLevelName = classLevelLabel;
  protected readonly contractLabel = contractLabel;
  protected readonly departmentLabel = departmentLabel;
  protected readonly shiftLabel = shiftLabel;
  protected readonly qualificationMax = STAFF_QUALIFICATION_MAX_LENGTH;
  protected readonly designationMax = STAFF_DESIGNATION_MAX_LENGTH;
  protected readonly pinMax = STAFF_BIOMETRIC_PIN_MAX_LENGTH;
  protected readonly certificationsMax = STAFF_CERTIFICATIONS_MAX_LENGTH;
}
