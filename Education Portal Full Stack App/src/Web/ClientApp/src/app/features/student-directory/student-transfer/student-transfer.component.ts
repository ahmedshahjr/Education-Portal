import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../../shared/services/toast.service';
import { CampusScopeService } from '../../../core/campus/campus-scope.service';
import { RightsService } from '../../../core/rights/rights.service';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import {
  ClassOfferingDto,
  ClassOfferingsClient,
  AccessRight,
  EnrolmentStatus,
  EnrolmentsClient,
  StudentEnrolmentDto,
  TransferStudentCommand,
} from '../../../web-api-client';
import { classLevelLabel } from '../../school-page/school-page.labels';

/**
 * Moves a student from the class they are in to another class offering (EDP-30). The server checks the Academic setup
 * Edit right, both campuses and the data lock, and it keeps the old enrolment in the history.
 */
@Component({
  selector: 'app-student-transfer',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-transfer.component.html',
  styleUrl: './student-transfer.component.css',
})
export class StudentTransferComponent {
  private readonly enrolments = inject(EnrolmentsClient);
  private readonly offerings = inject(ClassOfferingsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);
  private readonly campusScope = inject(CampusScopeService);

  /** The student's enrolments, as the profile shows them. */
  readonly studentEnrolments = input<readonly StudentEnrolmentDto[]>([]);
  /** Emitted after a transfer is saved, so the parent reloads the profile. */
  readonly transferred = output<void>();

  private readonly formDirective = viewChild(FormGroupDirective);
  protected readonly busy = signal(false);
  protected readonly offeringRows = signal<readonly ClassOfferingDto[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    enrolmentId: ['', Validators.required],
    classOfferingId: ['', Validators.required],
  });

  /** The enrolment picked in the form, as a signal so the target list follows the pick. */
  private readonly chosenEnrolmentId = toSignal(this.form.controls.enrolmentId.valueChanges, { initialValue: '' });

  /** Only enrolments that are still in class can be moved. */
  protected readonly activeEnrolments = computed(() => this.studentEnrolments().filter((e) => e.status === EnrolmentStatus.Active));

  /** The screen shows only to users with the Academic setup Edit right (the server checks it again on every request). */
  protected readonly canTransfer = computed(() => this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit));

  /**
   * Other class offerings of the same academic year with a free seat that the user may edit, on any campus (EDP-30). The chosen enrolment's campus
   * must be one the user may edit too, because the move closes that enrolment.
   */
  protected readonly targets = computed(() => {
    const chosen = this.activeEnrolments().find((e) => e.enrolmentId === this.chosenEnrolmentId());
    if (!chosen || !this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit, chosen.campusId)) {
      return [];
    }
    return this.offeringRows().filter(
      (o) =>
        o.id !== chosen.classOfferingId &&
        o.academicYear === chosen.academicYear &&
        (o.seatsAvailable ?? 0) > 0 &&
        o.campusId !== undefined && this.rights.can(MODULE_CODES.academicSetup, AccessRight.Edit, o.campusId),
    );
  });

  constructor() {
    this.offerings.getClassOfferings(undefined).pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe({
      next: (rows) => this.offeringRows.set(rows),
      error: () => this.offeringRows.set([]),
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

  protected transfer(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.enrolments
      .transferStudent(new TransferStudentCommand({ enrolmentId: value.enrolmentId, classOfferingId: value.classOfferingId }))
      .subscribe({
        next: () => {
          this.busy.set(false);
          // Resets the submitted state too, so the emptied fields do not show as errors.
          this.formDirective()?.resetForm({ enrolmentId: '', classOfferingId: '' });
          this.toast.success($localize`:@@students.transferDone:The student has been transferred.`);
          this.transferred.emit();
        },
        error: (err) => {
          this.busy.set(false);
          this.toast.error(err);
        },
      });
  }
}
