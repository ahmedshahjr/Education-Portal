import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { timeRangeValidator } from '../../shared/validation/date-validators';
import {
  CampusesClient,
  CheckTimetableConflictsQuery,
  CreateTimetableSlotCommand,
  TimetableConflictDto,
  TimetableSlotDto,
  TimetableSlotsClient,
  UpdateTimetableSlotCommand,
  Weekday,
} from '../../web-api-client';
import { fromApiTime, toApiTime } from '../academic-calendar/academic-calendar.logic';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { conflictLabel, ROOM_MAX_LENGTH, WEEKDAYS, weekdayLabel } from './timetable.logic';

/**
 * Adds or edits a lesson. Six fields and the clash check, so it is a page and not a dialog (ADR-024). A lesson is refused
 * when its teacher, its room or its class is already booked at that time; the form can check that before saving.
 */
@Component({
  selector: 'app-lesson-form-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './lesson-form.page.html',
})
export class LessonFormPage implements HasUnsavedChanges {
  private readonly client = inject(TimetableSlotsClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  protected readonly lookups = inject(AcademicsLookups);

  /** The lesson to edit, or null to add one. */
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('slotId');
  protected readonly heading = this.id ? $localize`:@@timetable.editHeading:Edit lesson` : $localize`:@@timetable.addHeading:Add a lesson`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@timetable.title:Timetable`, route: '/timetable' },
    { label: this.heading },
  ];
  protected readonly days = WEEKDAYS;
  protected readonly dayLabel = weekdayLabel;
  protected readonly conflictLabel = conflictLabel;
  protected readonly roomMax = ROOM_MAX_LENGTH;

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  /** False while the lesson to edit is not read yet, so nothing can be saved over it. */
  private readonly ready = signal(this.id === null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The clashes found by the last check, or null when the lesson was not checked. */
  protected readonly conflicts = signal<readonly TimetableConflictDto[] | null>(null);

  protected readonly form = inject(FormBuilder).group(
    {
      courseId: ['', Validators.required],
      day: [Weekday.Monday as Weekday, Validators.required],
      start: ['', Validators.required],
      end: ['', Validators.required],
      campusId: [null as string | null, Validators.required],
      room: ['', Validators.maxLength(ROOM_MAX_LENGTH)],
    },
    { validators: [timeRangeValidator('start', 'end')] }
  );

  constructor() {
    this.lookups.loadCourses();
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (campuses) => this.campuses.set(campuses.map((campus) => ({ id: campus.id, name: campus.name }))),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
    if (this.id) {
      // A lesson stays with its course.
      this.form.controls.courseId.disable();
      this.loadLesson(this.id);
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/timetable']);
  }

  /** Asks the server whether the lesson as typed clashes with another one, without saving it. */
  protected check(): void {
    if (!this.canSend()) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.conflicts.set(null);
    this.client
      .checkTimetableConflicts(
        new CheckTimetableConflictsQuery({ courseId: this.form.getRawValue().courseId ?? '', ...this.details(), slotId: this.id ?? undefined })
      )
      .subscribe({
        next: (conflicts) => {
          this.busy.set(false);
          this.conflicts.set(conflicts);
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  protected save(): void {
    if (!this.canSend()) {
      return;
    }
    const request: Observable<unknown> = this.id
      ? this.client.updateTimetableSlot(this.id, new UpdateTimetableSlotCommand(this.details()))
      : this.client.createTimetableSlot(new CreateTimetableSlotCommand({ courseId: this.form.getRawValue().courseId ?? '', ...this.details() }));
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@timetable.saved:Lesson saved.`);
        this.back();
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  private canSend(): boolean {
    return !this.busy() && this.ready() && readyToSave(this.form, this.host);
  }

  private fail(error: unknown): void {
    this.busy.set(false);
    this.errors.set(problemMessages(error));
    this.host.scrollIntoView?.({ block: 'start' });
  }

  private details() {
    const value = this.form.getRawValue();
    return {
      day: value.day ?? Weekday.Monday,
      start: toApiTime(value.start),
      end: toApiTime(value.end),
      campusId: value.campusId ?? undefined,
      room: value.room?.trim() || undefined,
    };
  }

  /** The API has no read of one lesson, so it is found in the list. */
  private loadLesson(id: string): void {
    this.client.getTimetableSlots(undefined).subscribe({
      next: (slots) => {
        const lesson = slots.find((slot) => slot.id === id);
        if (lesson) {
          this.fill(lesson);
        } else {
          this.errors.set([$localize`:@@timetable.notFound:This lesson was not found. It may have been removed.`]);
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private fill(lesson: TimetableSlotDto): void {
    this.form.reset({
      courseId: lesson.courseId,
      day: lesson.day,
      start: fromApiTime(lesson.start),
      end: fromApiTime(lesson.end),
      campusId: lesson.campusId ?? null,
      room: lesson.room ?? '',
    });
    this.ready.set(true);
  }
}
