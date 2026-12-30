import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { filter, forkJoin, Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  ApproveMarkSheetCommand,
  MarkSheetDetailDto,
  MarkSheetRowDto,
  MarkSheetsClient,
  MarkSheetStatus,
  RecordScoreCommand,
  ReopenMarkSheetCommand,
  ReturnMarkSheetCommand,
  ScoresClient,
  SubmitMarkSheetCommand,
} from '../../web-api-client';
import { markSheetStatusLabel, markSheetStatusTone } from './exam-labels';
import { ExamReasonData, ExamReasonDialog } from './exam-reason.dialog';
import { MarkSheetHistoryComponent } from './mark-sheet-history.component';
import { canReopen, canReview, canSubmit, PaperFlag, parseMarkDraft, savedFlagOf } from './exam-terms.logic';

/** One roster row that will be saved: its mark, its flag and the remarks typed (when any). */
interface RosterChange {
  row: MarkSheetRowDto;
  value: number;
  flag: PaperFlag;
  remarks: string | undefined;
}

/**
 * One paper's mark sheet (EDP-36): the roster with each student's marks as entered in the course, the class average and pass
 * rate, and the review. A teacher sends the sheet for review; the principal approves it or sends it back with remarks. The
 * server locks a submitted or approved sheet, so the screen only offers the steps the status allows.
 */
@Component({
  selector: 'app-mark-sheet-page',
  imports: [
    MatTableModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CalendarDatePipe,
    DataTableComponent,
    MarkSheetHistoryComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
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
  private readonly dialog = inject(MatDialog);
  protected readonly rights = inject(RightsService);

  protected readonly modules = MODULE_CODES;
  protected readonly access = AccessRight;
  protected readonly returnedStatus = MarkSheetStatus.ReturnedForCorrection;
  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';
  protected readonly paperId = this.route.snapshot.paramMap.get('paperId') ?? '';

  protected readonly sheet = signal<MarkSheetDetailDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The marks typed into the roster, by student id; a student not in the map keeps the saved mark (EDP-10). */
  protected readonly drafts = signal<Readonly<Record<string, string>>>({});
  /** Remarks typed per student (EDP-10). A remark is saved with the student's mark, so a row needs a mark to save a remark. */
  protected readonly remarkDrafts = signal<Readonly<Record<string, string>>>({});
  /** The absent or exempt choice typed per student (EDP-10). A student not in the map keeps the saved flag. */
  protected readonly flagDrafts = signal<Readonly<Record<string, PaperFlag>>>({});
  protected readonly savingMarks = signal(false);

  protected readonly canSubmitSheet = computed(() => {
    const current = this.sheet();
    return current !== null && canSubmit(current.status, current.editable) && this.rights.can(MODULE_CODES.exams, AccessRight.Edit);
  });
  protected readonly canReviewSheet = computed(() => {
    const current = this.sheet();
    return current !== null && canReview(current.status) && this.rights.can(MODULE_CODES.exams, AccessRight.Approve);
  });

  /** The principal can open an approved sheet again while the term's results are not out (EDP-36). */
  protected readonly canReopenSheet = computed(() => {
    const current = this.sheet();
    return current !== null && canReopen(current.status, current.termPublished) && this.rights.can(MODULE_CODES.exams, AccessRight.Approve);
  });
  protected readonly reopenLabel = $localize`:@@examTerms.reopen:Reopen for correction`;

  protected readonly statusLabel = markSheetStatusLabel;
  protected readonly statusTone = markSheetStatusTone;

  protected readonly columns: DataTableColumn<MarkSheetRowDto>[] = [
    { key: 'roll', header: $localize`:@@examTerms.colRoll:Roll #`, valueFn: (r) => r.rollNumber ?? '' },
    { key: 'student', header: $localize`:@@examTerms.colStudent:Student`, valueFn: (r) => r.studentName },
    { key: 'admission', header: $localize`:@@examTerms.colAdmission:Admission #`, valueFn: (r) => r.admissionNumber ?? '' },
    { key: 'marks', header: $localize`:@@examTerms.colObtained:Marks obtained`, valueFn: (r) => r.obtainedMarks ?? '' },
    { key: 'maximum', header: $localize`:@@examTerms.colMaxMarks:Max marks`, valueFn: () => this.sheet()?.maximumMarks ?? '' },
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

  /** The flag shown for a row: the choice typed, else the saved one. */
  protected flagOf(row: MarkSheetRowDto): PaperFlag {
    return this.flagDrafts()[row.studentId] ?? savedFlagOf(row);
  }

  protected setFlag(row: MarkSheetRowDto, flag: string): void {
    this.flagDrafts.update((current) => ({ ...current, [row.studentId]: flag as PaperFlag }));
  }

  /** True when a row was absent or exempt and is set back to a mark without one typed: the server needs the mark first. */
  protected needsMarkToClearFlag(row: MarkSheetRowDto): boolean {
    const typed = this.drafts()[row.studentId];
    return this.flagOf(row) === 'none' && savedFlagOf(row) !== 'none' && (typed === undefined || typed.trim() === '');
  }

  protected remarkOf(row: MarkSheetRowDto): string {
    return this.remarkDrafts()[row.studentId] ?? row.remarks ?? '';
  }

  protected setRemark(row: MarkSheetRowDto, text: string): void {
    this.remarkDrafts.update((current) => ({ ...current, [row.studentId]: text }));
  }

  /**
   * The rows whose mark, flag or remark differs from the saved ones. A blank mark box is not a change, so a mark cannot be cleared
   * here. An absent or exempt row is saved with its flag and no mark. A remark needs a row; a blank remark clears the saved one.
   */
  protected changedMarks(current: MarkSheetDetailDto): RosterChange[] {
    const changes: RosterChange[] = [];
    for (const row of current.rows) {
      const flag = this.flagOf(row);
      const flagChanged = flag !== savedFlagOf(row);
      const typed = this.drafts()[row.studentId];
      const remarkTyped = this.remarkDrafts()[row.studentId];
      const remarkChanged = remarkTyped !== undefined && (remarkTyped.trim() || null) !== (row.remarks ?? null);
      if (flag !== 'none') {
        if (flagChanged || remarkChanged) {
          changes.push({ row, value: 0, flag, remarks: remarkTyped });
        }
        continue;
      }
      const value = typed === undefined ? row.obtainedMarks : parseMarkDraft(typed, current.maximumMarks);
      if (value == null) {
        continue;
      }
      const markChanged = typed !== undefined && value !== row.obtainedMarks;
      if (markChanged || flagChanged || remarkChanged) {
        changes.push({ row, value, flag, remarks: remarkTyped });
      }
    }
    return changes;
  }

  /** True when every typed mark is valid, every flag change has its mark, and at least one row differs from the saved one. */
  protected canSaveMarks(current: MarkSheetDetailDto): boolean {
    const noInvalidMark = current.rows.every((row) => !this.isInvalidDraft(row, current.maximumMarks));
    const noUnfinishedFlag = current.rows.every((row) => !this.needsMarkToClearFlag(row));
    return noInvalidMark && noUnfinishedFlag && this.changedMarks(current).length > 0 && !this.busy() && !this.savingMarks();
  }

  protected isInvalidDraft(row: MarkSheetRowDto, maximum: number): boolean {
    const typed = this.drafts()[row.studentId];
    return this.flagOf(row) === 'none' && typed !== undefined && typed.trim() !== '' && parseMarkDraft(typed, maximum) === null;
  }

  /** The command for one changed row: a mark with its remarks, or an absent or exempt flag with no mark (EDP-10). */
  private scoreCommand({ value, flag, remarks }: RosterChange): RecordScoreCommand {
    if (flag === 'none') {
      return new RecordScoreCommand(remarks === undefined ? { value } : { value, remarks });
    }
    return new RecordScoreCommand({ value: 0, ...(flag === 'absent' ? { absent: true } : { exempt: true }), ...(remarks === undefined ? {} : { remarks }) });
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
      changes.map((change) => this.scores.recordScore(current.assessmentId, change.row.studentId, this.scoreCommand(change)))
    ).subscribe({
      next: () => {
        this.savingMarks.set(false);
        this.drafts.set({});
        this.remarkDrafts.set({});
        this.flagDrafts.set({});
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

  protected openReturn(): void {
    this.askReason(
      {
        heading: $localize`:@@examTerms.return:Send back`,
        hint: $localize`:@@examTerms.returnHint:The teacher can change the marks and send the sheet for review again.`,
        label: $localize`:@@examTerms.remarksForTeacher:Remarks for the teacher`,
        required: $localize`:@@examTerms.remarksRequired:Say what must be corrected.`,
        send: (remarks) => this.client.returnMarkSheet(new ReturnMarkSheetCommand({ examPaperId: this.paperId, remarks })),
      },
      $localize`:@@examTerms.returned:Mark sheet sent back for correction.`
    );
  }

  protected openReopen(): void {
    this.askReason(
      {
        heading: this.reopenLabel,
        hint: $localize`:@@examTerms.reopenHint:The marks can be changed again, and the sheet needs a new approval.`,
        label: $localize`:@@examTerms.reason:Reason`,
        required: $localize`:@@examTerms.reasonRequired:Enter the reason.`,
        send: (reason) => this.client.reopenMarkSheet(new ReopenMarkSheetCommand({ examPaperId: this.paperId, reason })),
      },
      $localize`:@@examTerms.reopened:Mark sheet reopened for correction.`
    );
  }

  /** Asks for the reason of a review step, sends it, and reads the sheet again. */
  private askReason(data: ExamReasonData, done: string): void {
    this.dialog
      .open<ExamReasonDialog, ExamReasonData, boolean>(ExamReasonDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => {
        this.toast.success(done);
        this.load();
      });
  }

  /** Runs one review step, then shows the server's answer and reads the sheet again. */
  private act(call: () => Observable<void>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    call().subscribe({
      next: () => {
        this.busy.set(false);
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
