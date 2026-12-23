import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusesClient,
  FeeConcessionDto,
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
  CONCESSION_MAX_PERCENT,
  CONCESSION_REASON_MAX_LENGTH,
  concessionDiscountLabel,
  concessionHeadsLabel,
  concessionKindLabel,
  concessionStatusLabel,
} from './fee-concessions.logic';

/**
 * Fee concessions of a campus (EDP-40): the concessions proposed for its students, and a form that proposes one. A proposed
 * concession waits for approval. The server checks every rule again; the form mirrors its limits first.
 */
@Component({
  selector: 'app-fee-concessions-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './fee-concessions.page.html',
  styleUrl: './fee-concessions.page.css',
})
export class FeeConcessionsPage {
  private readonly concessions = inject(FeeConcessionsClient);
  private readonly students = inject(StudentsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly feeHeadsClient = inject(FeeHeadsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly studentOptions = signal<readonly StudentDirectoryItemDto[]>([]);
  readonly feeHeads = signal<readonly FeeHeadDto[]>([]);
  readonly rows = signal<readonly FeeConcessionDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  /** Shows a student's name in place of the id the concession carries. */
  protected studentName(studentId: string): string {
    const student = this.studentOptions().find((s) => s.id === studentId);
    return student ? `${student.firstName} ${student.lastName}` : studentId;
  }

  protected readonly columns: DataTableColumn<FeeConcessionDto>[] = [
    { key: 'student', header: $localize`:@@fees.concession.student:Student`, valueFn: (c) => this.studentName(c.studentId), sortable: true },
    { key: 'kind', header: $localize`:@@fees.concession.kind:Kind`, valueFn: (c) => concessionKindLabel(c.kind), sortable: true },
    { key: 'discount', header: $localize`:@@fees.concession.discount:Discount`, valueFn: (c) => concessionDiscountLabel(c.discountType, c.value) },
    { key: 'valid', header: $localize`:@@fees.concession.valid:Valid`, valueFn: (c) => `${c.validFrom.toISOString().slice(0, 10)} – ${c.validTo.toISOString().slice(0, 10)}` },
    { key: 'heads', header: $localize`:@@fees.concession.heads:Applicable heads`, valueFn: (c) => concessionHeadsLabel(c.feeHeadCodes) },
    { key: 'status', header: $localize`:@@fees.concession.statusColumn:Status`, valueFn: (c) => concessionStatusLabel(c.status), sortable: true },
    { key: 'reason', header: $localize`:@@fees.concession.reason:Reason`, valueFn: (c) => c.reason },
  ];

  /** The form that proposes a concession. Its limits are the server's. */
  readonly form = this.formBuilder.nonNullable.group({
    studentId: ['', Validators.required],
    kind: [FeeConcessionKind.Merit as FeeConcessionKind, Validators.required],
    feeHeadIds: [[] as string[]],
    discountType: [FeeDiscountType.Percent as FeeDiscountType, Validators.required],
    value: [0, [Validators.required, Validators.min(0.01)]],
    validFrom: [null as Date | null, Validators.required],
    validTo: [null as Date | null, Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(CONCESSION_REASON_MAX_LENGTH)]],
  });

  protected readonly kindOptions = Object.values(FeeConcessionKind);
  protected readonly discountOptions = Object.values(FeeDiscountType);
  protected readonly kindLabel = concessionKindLabel;
  protected readonly discountLabel = (type: FeeDiscountType) =>
    type === FeeDiscountType.Percent
      ? $localize`:@@fees.concession.discount.percent:Percent`
      : $localize`:@@fees.concession.discount.amount:Amount`;
  protected readonly maxReason = CONCESSION_REASON_MAX_LENGTH;
  protected readonly maxPercent = CONCESSION_MAX_PERCENT;

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
    this.feeHeadsClient.getFeeHeads().subscribe({
      next: (list) => this.feeHeads.set(list),
      error: () => this.feeHeads.set([]),
    });
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.rows.set(null);
    this.load();
  }

  protected load(): void {
    const campus = this.campusId();
    if (campus === null) {
      return;
    }

    this.loadError.set(null);
    this.students.getDirectory(undefined, campus).subscribe({
      next: (list) => this.studentOptions.set(list),
      error: () => this.studentOptions.set([]),
    });
    this.concessions.getFeeConcessions(campus, undefined, undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  propose(): void {
    const campus = this.campusId();
    const value = this.form.getRawValue();
    const percentTooHigh = value.discountType === FeeDiscountType.Percent && value.value > CONCESSION_MAX_PERCENT;
    const datesOutOfOrder = !!value.validFrom && !!value.validTo && value.validTo < value.validFrom;
    if (campus === null || this.form.invalid || percentTooHigh || datesOutOfOrder) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.concessions
      .proposeFeeConcession(
        new ProposeFeeConcessionCommand({
          studentId: value.studentId,
          campusId: campus,
          kind: value.kind,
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
          this.saving.set(false);
          this.form.patchValue({ value: 0, reason: '', feeHeadIds: [], validFrom: null, validTo: null });
          this.toast.success($localize`:@@fees.concession.proposed:The concession is proposed and waits for approval.`);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
