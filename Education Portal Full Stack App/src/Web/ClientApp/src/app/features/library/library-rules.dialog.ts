import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { LibraryClient, UpdateLibrarySettingsCommand } from '../../web-api-client';
import { RULE_MAX_DAILY_FINE, RULE_MAX_FINE_CAP, RULE_MAX_LOAN_DAYS, RULE_MAX_LOANS } from './library.logic';

/** The smallest and largest value of a rule, the same as the server's. */
interface Range {
  readonly min: number;
  readonly max: number;
}

const LOANS: Range = { min: 1, max: RULE_MAX_LOANS };
const LOAN_DAYS: Range = { min: 1, max: RULE_MAX_LOAN_DAYS };
const DAILY_FINE: Range = { min: 0, max: RULE_MAX_DAILY_FINE };
const FINE_CAP: Range = { min: 0, max: RULE_MAX_FINE_CAP };
const within = ({ min, max }: Range) => [Validators.required, Validators.min(min), Validators.max(max)];

/** Changes the school's circulation rules (EDP-67). */
@Component({
  selector: 'app-library-rules-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-rules.dialog.html',
})
export class LibraryRulesDialog {
  private readonly dialogRef = inject<MatDialogRef<LibraryRulesDialog, boolean>>(MatDialogRef);
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly ranges = { maxStudentLoans: LOANS, maxStaffLoans: LOANS, loanDays: LOAN_DAYS, dailyFine: DAILY_FINE, fineCap: FINE_CAP };
  /** Nothing can be saved over rules that were not read. */
  private readonly loaded = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).group({
    maxStudentLoans: [null as number | null, within(LOANS)],
    maxStaffLoans: [null as number | null, within(LOANS)],
    loanDays: [null as number | null, within(LOAN_DAYS)],
    dailyFine: [null as number | null, within(DAILY_FINE)],
    fineCap: [null as number | null, within(FINE_CAP)],
  });

  constructor() {
    this.library.getSettings().subscribe({
      next: ({ maxStudentLoans, maxStaffLoans, loanDays, dailyFine, fineCap }) => {
        this.form.reset({ maxStudentLoans, maxStaffLoans, loanDays, dailyFine, fineCap });
        this.loaded.set(true);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** The message for a rule outside its range. */
  protected rangeText({ min, max }: Range): string {
    return $localize`:@@library.ruleRange:Enter a number from ${min}:min: to ${max}:max:.`;
  }

  protected save(): void {
    if (this.busy() || !this.loaded() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    const command = new UpdateLibrarySettingsCommand({
      maxStudentLoans: value.maxStudentLoans!,
      maxStaffLoans: value.maxStaffLoans!,
      loanDays: value.loanDays!,
      dailyFine: value.dailyFine!,
      fineCap: value.fineCap!,
    });
    this.library.updateSettings(command).subscribe({
      next: () => {
        this.toast.success($localize`:@@library.rulesSaved:The library rules are saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
