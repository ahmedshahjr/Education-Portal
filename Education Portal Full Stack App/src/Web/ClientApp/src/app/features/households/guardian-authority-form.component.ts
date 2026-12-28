import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { HouseholdGuardianDto, SetGuardianAuthorityCommand, UserDetailsClient } from '../../web-api-client';

/** Sets what one guardian may do for one student (EDP-31). Administrators only; the server checks it again. */
@Component({
  selector: 'app-guardian-authority-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatCheckboxModule, MatFormFieldModule, MatSelectModule],
  templateUrl: './guardian-authority-form.component.html',
  styleUrl: './households.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GuardianAuthorityFormComponent {
  readonly guardians = input.required<readonly HouseholdGuardianDto[]>();
  readonly saved = output<void>();

  private readonly client = inject(UserDetailsClient);
  private readonly toast = inject(ToastService);

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    link: [null as HouseholdGuardianDto | null, Validators.required],
    hasLegalCustody: [false],
    canCollectStudent: [false],
    receivesAcademicNotices: [false],
    receivesFinancialNotices: [false],
  });

  constructor() {
    // Choosing a guardian shows the flags that guardian has now.
    this.form.controls.link.valueChanges.pipe(takeUntilDestroyed()).subscribe((link) => {
      if (link) {
        this.form.patchValue({
          hasLegalCustody: link.hasLegalCustody,
          canCollectStudent: link.canCollectStudent,
          receivesAcademicNotices: link.receivesAcademicNotices,
          receivesFinancialNotices: link.receivesFinancialNotices,
        });
      }
    });
  }

  protected save(): void {
    const { link, ...flags } = this.form.getRawValue();
    if (!link) {
      this.form.markAllAsTouched();
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    const command = new SetGuardianAuthorityCommand({ parentId: link.guardianId, studentId: link.studentId, ...flags });
    this.client.setGuardianAuthority(link.guardianId, link.studentId, command).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@households.authoritySaved:Guardian authority saved.`);
        this.saved.emit();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
