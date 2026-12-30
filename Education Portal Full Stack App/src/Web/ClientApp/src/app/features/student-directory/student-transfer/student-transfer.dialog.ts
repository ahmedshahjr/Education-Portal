import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { CampusScopeService } from '../../../core/campus/campus-scope.service';
import { problemMessages } from '../../../core/http/problem-details';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../../shared/services/toast.service';
import { AccessRight, ClassOfferingDto, ClassOfferingsClient, EnrolmentsClient, StudentEnrolmentDto, TransferStudentCommand } from '../../../web-api-client';
import { classLevelLabel } from '../../school-page/school-page.labels';

export interface StudentTransferData {
  /** The enrolments that are still in class; only these can be moved. */
  readonly enrolments: readonly StudentEnrolmentDto[];
}

/**
 * Moves a student from the class they are in to another class offering (EDP-30). The server checks the Academic setup
 * Edit right, both campuses and the data lock, and it keeps the old enrolment in the history.
 */
@Component({
  selector: 'app-student-transfer-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-transfer.dialog.html',
})
export class StudentTransferDialog {
  protected readonly enrolments = inject<StudentTransferData>(MAT_DIALOG_DATA).enrolments;
  private readonly dialogRef = inject<MatDialogRef<StudentTransferDialog, boolean>>(MatDialogRef);
  private readonly client = inject(EnrolmentsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);
  private readonly campusScope = inject(CampusScopeService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    enrolmentId: [this.enrolments.length === 1 ? this.enrolments[0].enrolmentId : '', Validators.required],
    classOfferingId: ['', Validators.required],
  });

  /** The enrolment picked in the form, as a signal so the target list follows the pick. */
  private readonly chosenEnrolmentId = toSignal(this.form.controls.enrolmentId.valueChanges, { initialValue: this.form.controls.enrolmentId.value });

  /**
   * Other class offerings of the same academic year with a free seat that the user may edit, on any campus (EDP-30). The chosen enrolment's campus
   * must be one the user may edit too, because the move closes that enrolment.
   */
  protected readonly targets = computed(() => {
    const chosen = this.enrolments.find((e) => e.enrolmentId === this.chosenEnrolmentId());
    if (!chosen || !this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit, chosen.campusId)) {
      return [];
    }
    return this.offerings().filter(
      (o) =>
        o.id !== chosen.classOfferingId &&
        o.academicYear === chosen.academicYear &&
        (o.seatsAvailable ?? 0) > 0 &&
        o.campusId !== undefined && this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit, o.campusId),
    );
  });

  constructor() {
    inject(ClassOfferingsClient).getClassOfferings(undefined).subscribe({
      next: (rows) => this.offerings.set(rows),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  protected enrolmentLabel(e: StudentEnrolmentDto): string {
    return e.level ? `${classLevelLabel(e.level)} · ${e.academicYear}` : e.academicYear;
  }

  protected offeringLabel(o: ClassOfferingDto): string {
    const campus = this.campusScope.campuses().find((c) => c.id === o.campusId)?.name;
    const label = o.level ? `${classLevelLabel(o.level)} · ${o.academicYear}` : o.academicYear;
    return campus ? `${label} · ${campus}` : label;
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.client.transferStudent(new TransferStudentCommand(this.form.getRawValue())).subscribe({
      next: () => {
        this.toast.success($localize`:@@students.transferDone:The student has been transferred.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
