import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AccessRight, ExamTermDto, ExamTermsClient, MarkSheetSummaryDto, UnpublishExamTermCommand } from '../../web-api-client';
import { ExamPaperApi } from './exam-terms.api';
import { markSheetStatusLabel, markSheetStatusTone, termStatusLabel, termStatusTone } from './exam-labels';
import { ExamReasonFormComponent } from './exam-reason-form.component';
import { paperMarksProblem, PAPER_WEIGHT_MAX } from './exam-terms.logic';


/**
 * One exam term (EDP-36, results in EDP-37): its papers with their mark sheets, the form that adds a paper, and the publishing of
 * the term once every paper is approved. Each action is checked by the server; the buttons follow the signed-in user's rights.
 */
@Component({
  selector: 'app-exam-term-detail-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CalendarDatePipe,
    ExamReasonFormComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-term-detail.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamTermDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly termsClient = inject(ExamTermsClient);
  private readonly paperApi = inject(ExamPaperApi);
  private readonly toast = inject(ToastService);
  protected readonly lookups = inject(AcademicsLookups);
  protected readonly rights = inject(RightsService);

  protected readonly modules = MODULE_CODES;
  protected readonly access = AccessRight;
  protected readonly weightMax = PAPER_WEIGHT_MAX;
  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';

  protected readonly term = signal<ExamTermDto | null>(null);
  protected readonly sheets = signal<readonly MarkSheetSummaryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly adding = signal(false);
  protected readonly takingBack = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly statusLabel = markSheetStatusLabel;
  protected readonly statusTone = markSheetStatusTone;
  protected readonly termStatusLabel = termStatusLabel;
  protected readonly termStatusTone = termStatusTone;
  protected readonly takeBackLabel = $localize`:@@examTerms.takeBack:Take results back`;

  /** The papers can change only while the results are not out. The server refuses them otherwise. */
  protected readonly canAddPaper = computed(() => this.term()?.isPublished === false && this.rights.can(MODULE_CODES.exams, AccessRight.Create));
  protected readonly canPublish = computed(() => this.term()?.isPublished === false && this.rights.can(MODULE_CODES.exams, AccessRight.Approve));
  protected readonly canTakeBack = computed(() => this.term()?.isPublished === true && this.rights.can(MODULE_CODES.exams, AccessRight.Approve));

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly form = inject(FormBuilder).nonNullable.group({
    courseId: ['', Validators.required],
    paperDate: ['', Validators.required],
    maximumMarks: [100, [Validators.required, Validators.min(0.01)]],
    passingMarks: [40, [Validators.required, Validators.min(0)]],
    weight: [100, [Validators.required, Validators.min(0), Validators.max(PAPER_WEIGHT_MAX)]],
  });

  ngOnInit(): void {
    this.lookups.loadCourses();
    this.load();
  }

  private load(): void {
    this.loadError.set(null);
    this.termsClient.getExamTerms(undefined).subscribe({
      next: (terms) => this.term.set(terms.find((t) => t.id === this.termId) ?? null),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.termsClient.getMarkSheets(this.termId).subscribe({
      next: (rows) => this.sheets.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.form.reset({ courseId: '', paperDate: '', maximumMarks: 100, passingMarks: 40, weight: 100 });
    this.adding.set(true);
  }

  protected cancelAdd(): void {
    this.adding.set(false);
  }

  /** The marks rule is checked here before any request, as on the server: the maximum above zero, the pass mark within it. */
  protected get marksProblem(): 'maximum' | 'passing' | null {
    const value = this.form.getRawValue();
    return paperMarksProblem(value.maximumMarks, value.passingMarks);
  }

  protected addPaper(): void {
    if (this.form.invalid || this.marksProblem !== null) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.paperApi
      .createPaper({
        examTermId: this.termId,
        courseId: value.courseId,
        paperDate: value.paperDate,
        maximumMarks: value.maximumMarks,
        passingMarks: value.passingMarks,
        weight: value.weight,
      })
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.adding.set(false);
          this.toast.success($localize`:@@examTerms.paperAdded:Paper added.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  /** Publishes the term once every paper is approved (EDP-37). The server refuses it otherwise, and says why. */
  protected publish(): void {
    this.adding.set(false);
    this.change(this.termsClient.publishExamTerm(this.termId), $localize`:@@examTerms.published:Results published.`);
  }

  /** Takes the published results back with a reason, so a mark can be corrected (EDP-37). */
  protected takeBack(reason: string): void {
    this.change(
      this.termsClient.unpublishExamTerm(this.termId, new UnpublishExamTermCommand({ examTermId: this.termId, reason })),
      $localize`:@@examTerms.takenBack:Results taken back.`
    );
  }

  /** Runs one step on the term, then reads the term again so the badge and the buttons follow. */
  private change(call: Observable<unknown>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    call.subscribe({
      next: () => {
        this.busy.set(false);
        this.takingBack.set(false);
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
