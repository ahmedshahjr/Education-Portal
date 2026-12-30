import { ChangeDetectionStrategy, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { ToastService } from '../../shared/services/toast.service';
import {
  AssignHomeroomTeacherCommand,
  CampusDto,
  CampusesClient,
  ClassOfferingDto,
  ClassOfferingsClient,
  HomeroomsClient,
  UserDetailsClient,
  UserDetailsDto,
  UserType,
} from '../../web-api-client';

/** The section letter or name the server accepts: 1 to 10 characters, the same limit the server checks. */
export const HOMEROOM_SECTION_MAX_LENGTH = 10;

/**
 * Names a teacher as the homeroom teacher of one section of a class on a campus (EDP-63). The Academic setup module and the
 * Edit right are needed; the server checks them and the campus access on every request. The form mirrors the server's
 * section limit so a wrong value is shown before anything is sent.
 */
@Component({
  selector: 'app-homerooms-page',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homerooms.page.html',
})
export class HomeroomsPage implements HasUnsavedChanges {
  private readonly fb = inject(FormBuilder);
  private readonly homerooms = inject(HomeroomsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly usersClient = inject(UserDetailsClient);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly sectionMaxLength = HOMEROOM_SECTION_MAX_LENGTH;
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  protected readonly teachers = signal<readonly UserDetailsDto[]>([]);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly saving = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    campusId: ['', Validators.required],
    classOfferingId: ['', Validators.required],
    section: ['', [Validators.required, Validators.maxLength(HOMEROOM_SECTION_MAX_LENGTH)]],
    teacherId: ['', Validators.required],
  });

  /** Resetting through the directive also forgets that the form was sent, so the empty fields show no error. */
  private readonly formView = viewChild.required(FormGroupDirective);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.campusesClient.getCampuses().subscribe({
      next: (rows) => this.campuses.set(rows),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (rows) => this.offerings.set(rows),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.loadTeachers();
  }

  private loadTeachers(): void {
    this.usersClient.getUserDetails(UserType.Teacher).subscribe({
      next: (rows) => this.teachers.set(rows),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** Empties the form, after a question when something was typed: the screen has no list to go back to. */
  protected clear(): void {
    if (!this.form.dirty) {
      this.formView().resetForm();
      return;
    }
    this.confirmation.askToLeave().subscribe((leave) => {
      if (leave) {
        this.formView().resetForm();
      }
    });
  }

  /** The label of a class offering in the list: its class level and academic year. */
  protected offeringLabel(offering: ClassOfferingDto): string {
    return `${offering.level} ${offering.academicYear}`;
  }

  protected assign(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.homerooms
      .assignTeacher(
        undefined,
        new AssignHomeroomTeacherCommand({
          campusId: value.campusId,
          classOfferingId: value.classOfferingId,
          section: value.section.trim(),
          teacherId: value.teacherId,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          // The next section is often of the same class.
          this.formView().resetForm({ campusId: value.campusId, classOfferingId: value.classOfferingId });
          this.toast.success($localize`:@@homerooms.assigned:Homeroom teacher assigned.`);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
