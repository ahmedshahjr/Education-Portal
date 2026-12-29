import { ChangeDetectionStrategy, Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { AssignmentDto, AssignmentsClient } from '../../web-api-client';
import {
  buildUpdateCommand,
  dueNotBeforePublishedValidator,
  HOMEWORK_INSTRUCTIONS_MAX_LENGTH,
  HOMEWORK_TITLE_MAX_LENGTH,
  toDateTimeLocal,
} from './homework-assignments.logic';

/** Edits the title, instructions and due time of one published homework. */
@Component({
  selector: 'app-homework-edit',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-edit.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkEditComponent implements OnInit {
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);

  readonly assignment = input.required<AssignmentDto>();
  readonly saved = output<void>();
  readonly cancelled = output<void>();

  protected readonly titleMax = HOMEWORK_TITLE_MAX_LENGTH;
  protected readonly instructionsMax = HOMEWORK_INSTRUCTIONS_MAX_LENGTH;

  /** Read by the due-date rule, which first runs before the assignment is bound. */
  private publishedAt: Date | null = null;
  protected readonly editError = signal<string | null>(null);
  protected readonly editBusy = signal(false);
  protected readonly editForm = inject(FormBuilder).group({
    title: ['', [Validators.required, Validators.maxLength(HOMEWORK_TITLE_MAX_LENGTH)]],
    instructions: ['', Validators.maxLength(HOMEWORK_INSTRUCTIONS_MAX_LENGTH)],
    dueAt: ['', [Validators.required, dueNotBeforePublishedValidator(() => this.publishedAt)]],
  });
  /** Opens the edit form with the assignment's current title, instructions and due time. */
  ngOnInit(): void {
    const assignment = this.assignment();
    this.publishedAt = assignment.publishedAt;
    this.editForm.reset({
      title: assignment.title,
      instructions: assignment.instructions ?? '',
      dueAt: toDateTimeLocal(assignment.dueAt),
    });
  }

  /** Saves the edited title, instructions and due time, then shows the list again. */
  protected saveEdit(): void {
    const assignment = this.assignment();
    if (this.editBusy()) return;
    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }
    this.editBusy.set(true);
    this.editError.set(null);
    this.assignments.updateAssignment(buildUpdateCommand(assignment.id, this.editForm.getRawValue())).subscribe({
      next: () => {
        this.editBusy.set(false);
        this.toast.success($localize`:@@homework.updated:Homework updated.`);
        this.saved.emit();
      },
      error: (error: unknown) => {
        this.editBusy.set(false);
        this.editError.set(problemMessages(error)[0]);
      },
    });
  }
}
