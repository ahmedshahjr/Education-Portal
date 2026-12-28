import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RETURN_REMARKS_MAX_LENGTH } from './exam-terms.logic';

/**
 * Asks for the reason of a correction (EDP-36, EDP-37): reopening an approved mark sheet, or taking published results back. The
 * reason is required and limited as on the server. The page that shows it sends the request.
 */
@Component({
  selector: 'app-exam-reason-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-reason-form.component.html',
  styleUrl: '../academics/academics.css',
})
export class ExamReasonFormComponent {
  readonly submitLabel = input.required<string>();
  readonly busy = input(false);
  readonly confirmed = output<string>();
  readonly cancelled = output<void>();

  protected readonly reasonMax = RETURN_REMARKS_MAX_LENGTH;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(RETURN_REMARKS_MAX_LENGTH)]],
  });

  protected confirm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.confirmed.emit(this.form.getRawValue().reason.trim());
  }
}
