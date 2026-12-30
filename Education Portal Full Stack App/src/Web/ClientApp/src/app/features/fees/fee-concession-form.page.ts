import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, EMPTY, of, startWith, switchMap } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  FeeConcessionKind,
  FeeConcessionsClient,
  FeeDiscountType,
  FeeHeadDto,
  FeeHeadsClient,
  ProposeFeeConcessionCommand,
  StudentDirectoryItemDto,
  StudentsClient,
} from '../../web-api-client';
import {
  CONCESSION_ACADEMIC_YEAR_MAX_LENGTH,
  CONCESSION_MAX_PERCENT,
  CONCESSION_REASON_MAX_LENGTH,
  concessionKindLabel,
} from './fee-concessions.logic';

/** A percentage discount is at most the whole fee; an amount has no upper limit. */
function percentTooHigh(control: AbstractControl): ValidationErrors | null {
  const type = control.parent?.get('discountType')?.value;
  return type === FeeDiscountType.Percent && control.value > CONCESSION_MAX_PERCENT ? { percent: true } : null;
}

/** The last valid day is not before the first. */
function endsBeforeStart(control: AbstractControl): ValidationErrors | null {
  const start: Date | null = control.parent?.get('validFrom')?.value ?? null;
  return start && control.value && control.value < start ? { order: true } : null;
}

/**
 * Proposes a concession for a student of a campus (EDP-40). Ten fields, so it is a page (ADR-024). A proposed concession
 * waits for approval and cannot be edited. The server checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-fee-concession-form-page',
  imports: [ReactiveFormsModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './fee-concession-form.page.html',
})
export class FeeConcessionFormPage implements HasUnsavedChanges {
  private readonly concessions = inject(FeeConcessionsClient);
  private readonly students = inject(StudentsClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = $localize`:@@fees.concession.proposeHeading:Propose a concession`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@fees.concession.listHeading:Concessions`, route: '/fees/concessions' },
    { label: this.heading },
  ];
  protected readonly kindOptions = Object.values(FeeConcessionKind);
  protected readonly discountOptions = Object.values(FeeDiscountType);
  protected readonly kindLabel = concessionKindLabel;
  protected readonly discountLabel = (type: FeeDiscountType) =>
    type === FeeDiscountType.Percent
      ? $localize`:@@fees.concession.discount.percent:Percent`
      : $localize`:@@fees.concession.discount.amount:Amount`;
  protected readonly maxReason = CONCESSION_REASON_MAX_LENGTH;
  protected readonly maxAcademicYear = CONCESSION_ACADEMIC_YEAR_MAX_LENGTH;

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly studentOptions = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly feeHeads = signal<readonly FeeHeadDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [inject(ActivatedRoute).snapshot.queryParamMap.get('campusId') ?? '', Validators.required],
    studentId: ['', Validators.required],
    kind: [FeeConcessionKind.Merit as FeeConcessionKind, Validators.required],
    feeHeadIds: [[] as string[]],
    discountType: [FeeDiscountType.Percent as FeeDiscountType, Validators.required],
    value: [0, [Validators.required, Validators.min(0.01), percentTooHigh]],
    academicYear: ['', [Validators.required, Validators.maxLength(CONCESSION_ACADEMIC_YEAR_MAX_LENGTH)]],
    validFrom: [null as Date | null, Validators.required],
    validTo: [null as Date | null, [Validators.required, endsBeforeStart]],
    reason: ['', [Validators.required, Validators.maxLength(CONCESSION_REASON_MAX_LENGTH)]],
  });

  constructor() {
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (list) => this.campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name }))),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
    inject(FeeHeadsClient)
      .getFeeHeads()
      .subscribe({
        next: (list) => this.feeHeads.set(list),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });

    const { campusId, studentId, discountType, value, validFrom, validTo } = this.form.controls;
    campusId.valueChanges
      .pipe(
        startWith(campusId.value),
        switchMap((campus) => {
          studentId.setValue('');
          this.studentOptions.set([]);
          return campus ? this.studentsOf(campus) : of([]);
        }),
        takeUntilDestroyed(),
      )
      .subscribe((list) => this.studentOptions.set(list));
    // The limit of the value depends on the discount type, and the last day on the first one.
    discountType.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => value.updateValueAndValidity());
    validFrom.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => validTo.updateValueAndValidity());
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/fees/concessions'], { queryParams: { campusId: this.form.controls.campusId.value || null } });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.concessions
      .proposeFeeConcession(
        new ProposeFeeConcessionCommand({
          studentId: value.studentId,
          campusId: value.campusId,
          kind: value.kind,
          academicYear: value.academicYear.trim(),
          feeHeadIds: value.feeHeadIds,
          discountType: value.discountType,
          value: value.value,
          validFrom: value.validFrom!,
          validTo: value.validTo!,
          reason: value.reason,
        }),
      )
      .subscribe({
        next: () => {
          this.form.markAsPristine();
          this.toast.success($localize`:@@fees.concession.proposed:The concession is proposed and waits for approval.`);
          this.back();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }

  private studentsOf(campus: string) {
    return this.students.getDirectory(undefined, campus, undefined, undefined, undefined, undefined, undefined).pipe(
      catchError((error: unknown) => {
        this.errors.set(problemMessages(error));
        return EMPTY;
      }),
    );
  }
}
