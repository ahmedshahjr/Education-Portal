import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { submitChange } from '../../shared/forms/submit-change';
import { ToastService } from '../../shared/services/toast.service';
import { LibraryClient, UpdateLibrarySettingsCommand } from '../../web-api-client';
import { RULE_MAX_DAILY_FINE, RULE_MAX_FINE_CAP, RULE_MAX_LOAN_DAYS, RULE_MAX_LOANS } from './library.logic';

/** The school's circulation rules (EDP-67): loads them and saves a change. */
@Component({
  selector: 'app-library-rules-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-rules-form.component.html',
  styleUrl: './library.page.css',
})
export class LibraryRulesFormComponent {
  private readonly library = inject(LibraryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  protected readonly saving = signal(false);

  /** The school's circulation rules. The limits are the server's, so a value out of range is shown in the field. */
  readonly rulesForm = this.formBuilder.nonNullable.group({
    maxStudentLoans: [2, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOANS)]],
    maxStaffLoans: [5, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOANS)]],
    loanDays: [14, [Validators.required, Validators.min(1), Validators.max(RULE_MAX_LOAN_DAYS)]],
    dailyFine: [1, [Validators.required, Validators.min(0), Validators.max(RULE_MAX_DAILY_FINE)]],
    fineCap: [20, [Validators.required, Validators.min(0), Validators.max(RULE_MAX_FINE_CAP)]],
  });

  constructor() {
    this.loadRules();
  }

  saveRules(): void {
    if (this.rulesForm.invalid) {
      this.rulesForm.markAllAsTouched();
      return;
    }

    submitChange(this.library.updateSettings(new UpdateLibrarySettingsCommand(this.rulesForm.getRawValue())), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@library.rulesSaved:The library rules are saved.`,
      done: () => undefined,
    });
  }

  private loadRules(): void {
    this.library.getSettings().subscribe({
      next: (rules) => this.rulesForm.reset({ maxStudentLoans: rules.maxStudentLoans, maxStaffLoans: rules.maxStaffLoans, loanDays: rules.loanDays, dailyFine: rules.dailyFine, fineCap: rules.fineCap }),
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
