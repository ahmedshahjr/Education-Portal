import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CoursesClient, CreateCourseCommand } from '../../web-api-client';
import { AcademicsLookups } from './academics-lookups.service';
import { offeringLabel, personName } from './academics.logic';

export const COURSE_NAME_MAX_LENGTH = 100;

/** Adds a course to a class offering and gives it a teacher. Closes with true when it is saved. */
@Component({
  selector: 'app-course-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './course-form.dialog.html',
})
export class CourseFormDialog {
  private readonly dialogRef = inject<MatDialogRef<CourseFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(CoursesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** The classes and teachers the courses list has read. */
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly offeringLabel = offeringLabel;
  protected readonly personName = personName;
  protected readonly nameMax = COURSE_NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    classOfferingId: ['', Validators.required],
    name: ['', [Validators.required, Validators.maxLength(COURSE_NAME_MAX_LENGTH)]],
    teacherId: ['', Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.client.createCourse(new CreateCourseCommand({ ...value, name: value.name.trim() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@academics.courseSaved:Course added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
