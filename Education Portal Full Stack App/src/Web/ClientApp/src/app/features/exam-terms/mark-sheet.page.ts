import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin, Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  ApproveMarkSheetCommand,
  MarkSheetDetailDto,
  MarkSheetRowDto,
  MarkSheetsClient,
  MarkSheetStatus,
  RecordScoreCommand,
  ReturnMarkSheetCommand,
  ScoresClient,
  SubmitMarkSheetCommand,
} from '../../web-api-client';
import { canReview, canSubmit, markSheetStatusKey, parseMarkDraft, RETURN_REMARKS_MAX_LENGTH } from './exam-terms.logic';

/**
 * One paper's mark sheet (EDP-36): the roster with each student's marks as entered in the course, the class average and pass
 * rate, and the review. A teacher sends the sheet for review; the principal approves it or sends it back with remarks. The
 * server locks a submitted or approved sheet, so the screen only offers the steps the status allows.
 */
@Component({
  selector: 'app-mark-sheet-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    CalendarDatePipe,
    DataTableComponent,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './mark-sheet.page.html',
  styleUrl: '../academics/academics.css',
})
export class MarkSheetPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly client = inject(MarkSheetsClient);
  private readonly scores = inject(ScoresClient);
  private readonly toast = inject(ToastService);
  protected readonly rights = inject(RightsService);

  protected readonly modules = MODULE_CODES;
  protected readonly access = AccessRight;
  protected readonly remarksMax = RETURN_REMARKS_MAX_LENGTH;
  protected readonly returnedStatus = MarkSheetStatus.ReturnedForCorrection;
  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';
  protected readonly paperId = this.route.snapshot.paramMap.get('paperId') ?? '';

  protected readonly sheet = signal<MarkSheetDetailDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly returning = signal(false);
  /** The marks typed into the roster, by student id; a student not in the map keeps the saved mark (EDP-10). */
  protected readonly drafts = signal<Readonly<Record<string, string>>>({});
  /** Remarks typed per student (EDP-10). A remark is saved with the student's mark, so a row needs a mark to save a remark. */
  protected readonly remarkDrafts = signal<Readonly<Record<string, string>>>({});
  protected readonly savingMarks = signal(false);

  protected readonly canSubmitSheet = computed(() => {
    const current = this.sheet();
    return current !== null && canSubmit(current.status, current.editable) && this.rights.can(MODULE_CODES.exams, AccessRight.Edit);
  });
  protected readonly canReviewSheet = computed(() => {
    const current = this.sheet();
    return current !== null && canReview(current.status) && this.rights.can(MODULE_CODES.exams, AccessRight.Approve);
  });

  protected readonly form = inject(FormBuilder).nonNullable.group({
    remarks: ['', [Validators.required, Validators.maxLength(RETURN_REMARKS_MAX_LENGTH)]],
  });

  protected readonly statusLabel = (status: MarkSheetStatus): string => {
    switch (markSheetStatusKey(status)) {
      case 'draft':
        return $localize`:@@examTerms.statusDraft:Draft`;
      case 'submitted':
        return $localize`:@@examTerms.statusSubmitted:Submitted`;
      case 'returned':
        return $localize`:@@examTerms.statusReturned:Returned for correction`;
      case 'approved':
        return $localize`:@@examTerms.statusApproved:Approved`;
    }
  };

  protected readonly columns: DataTableColumn<MarkSheetRowDto>[] = [
    { key: 'roll', header: $localize`:@@examTerms.colRoll:Roll #`, valueFn: (r) => r.rollNumber ?? '' },
    { key: 'student', header: $localize`:@@examTerms.colStudent:Student`, valueFn: (r) => r.studentName },
    { key: 'admission', header: $localize`:@@examTerms.colAdmission:Admission #`, valueFn: (r) => r.admissionNumber ?? '' },
    { key: 'marks', header: $localize`:@@examTerms.colObtained:Marks obtained`, valueFn: (r) => r.obtainedMarks ?? '' },
    { key: 'grade', header: $localize`:@@examTerms.colGrade:Grade`, valueFn: (r) => r.grade ?? '' },
    { key: 'remarks', header: $localize`:@@examTerms.colRemarks:Remarks`, valueFn: (r) => r.remarks ?? '' },
    {
      key: 'result',
      header: $localize`:@@examTerms.colResult:Result`,
      valueFn: (r) => this.resultLabel(r),
    },
  ];

  /** The result shown for a row: exempt or absent first, then pass or fail once a mark is entered, else nothing. */
  protected resultLabel(row: MarkSheetRowDto): string {
    if (row.isExempt) {
      return $localize`:@@examTerms.exempt:Exempt`;
    }
    if (row.isAbsent) {
      return $localize`:@@examTerms.absent:Absent`;
    }
    if (row.obtainedMarks == null) {
      return '';
    }
    return row.passed ? $localize`:@@examTerms.passed:Passed` : $localize`:@@examTerms.failed:Failed`;
  }

  /** The text shown in a student's mark box: what was typed, else the saved mark. */
  protected draftOf(row: MarkSheetRowDto): string {
    return this.drafts()[row.studentId] ?? (row.obtainedMarks == null ? '' : String(row.obtainedMarks));
  }

  protected setDraft(row: MarkSheetRowDto, text: string): void {
    this.drafts.update((current) => ({ ...current, [row.studentId]: text }));
  }

  protected remarkOf(row: MarkSheetRowDto): string {
    return this.remarkDrafts()[row.studentId] ?? row.remarks ?? '';
  }

  protected setRemark(row: MarkSheetRowDto, text: string): void {
    this.remarkDrafts.update((current) => ({ ...current, [row.studentId]: text }));
  }

  /**
   * The rows whose mark or remark differs from the saved ones. A blank mark box is not a change, so a mark cannot be cleared here.
   * A remark needs a mark on the row; a blank remark clears the saved one.
   */
  protected changedMarks(current: MarkSheetDetailDto): { row: MarkSheetRowDto; value: number; remarks: string | undefined }[] {
    const changes: { row: MarkSheetRowDto; value: number; remarks: string | undefined }[] = [];
    for (const row of current.rows) {
      const typed = this.drafts()[row.studentId];
      const remarkTyped = this.remarkDrafts()[row.studentId];
      const value = typed === undefined ? row.obtainedMarks : parseMarkDraft(typed, current.maximumMarks);
      if (value == null) {
        continue;
      }
      const markChanged = typed !== undefined && value !== row.obtainedMarks;
      const remarkChanged = remarkTyped !== undefined && (remarkTyped.trim() || null) !== (row.remarks ?? null);
      if (markChanged || remarkChanged) {
        changes.push({ row, value, remarks: remarkTyped });
      }
    }
    return changes;
  }

  /** True when every typed mark is valid and at least one differs from the saved mark. */
  protected canSaveMarks(current: MarkSheetDetailDto): boolean {
    const noInvalidMark = current.rows.every((row) => !this.isInvalidDraft(row, current.maximumMarks));
    return noInvalidMark && this.changedMarks(current).length > 0 && !this.busy() && !this.savingMarks();
  }

  protected isInvalidDraft(row: MarkSheetRowDto, maximum: number): boolean {
    const typed = this.drafts()[row.studentId];
    return typed !== undefined && typed.trim() !== '' && parseMarkDraft(typed, maximum) === null;
  }

  protected saveMarks(): void {
    const current = this.sheet();
    if (current === null || !this.canSaveMarks(current)) {
      return;
    }
    const changes = this.changedMarks(current);
    this.savingMarks.set(true);
    this.errors.set([]);
    forkJoin(
      changes.map(({ row, value, remarks }) =>
        this.scores.recordScore(current.assessmentId, row.studentId, new RecordScoreCommand({ value, remarks }))
      )
    ).subscribe({
      next: () => {
        this.savingMarks.set(false);
        this.drafts.set({});
        this.remarkDrafts.set({});
        this.toast.success($localize`:@@examTerms.marksSaved:Marks saved.`);
        this.load();
      },
      error: (error: unknown) => {
        this.savingMarks.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.loadError.set(null);
    this.client.getMarkSheet(this.paperId).subscribe({
      next: (sheet) => this.sheet.set(sheet),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected submit(): void {
    this.act(() => this.client.submitMarkSheet(new SubmitMarkSheetCommand({ examPaperId: this.paperId })), $localize`:@@examTerms.submitted:Mark sheet sent for review.`);
  }

  protected approve(): void {
    this.act(() => this.client.approveMarkSheet(new ApproveMarkSheetCommand({ examPaperId: this.paperId })), $localize`:@@examTerms.approved:Mark sheet approved.`);
  }

  protected startReturn(): void {
    this.errors.set([]);
    this.form.reset({ remarks: '' });
    this.returning.set(true);
  }

  protected sendBack(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const remarks = this.form.getRawValue().remarks.trim();
    this.act(
      () => this.client.returnMarkSheet(new ReturnMarkSheetCommand({ examPaperId: this.paperId, remarks })),
      $localize`:@@examTerms.returned:Mark sheet sent back for correction.`,
      () => this.returning.set(false)
    );
  }

  /** Runs one review step, then shows the server's answer and reads the sheet again. */
  private act(call: () => Observable<void>, done: string, after?: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    call().subscribe({
      next: () => {
        this.busy.set(false);
        after?.();
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
