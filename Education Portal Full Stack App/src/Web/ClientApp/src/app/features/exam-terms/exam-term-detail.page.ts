import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { filter } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AccessRight, ExamTermDto, ExamTermsClient, MarkSheetSummaryDto, UnpublishExamTermCommand } from '../../web-api-client';
import { markSheetStatusLabel, markSheetStatusTone, termStatusLabel, termStatusTone } from './exam-labels';
import { ExamPaperFormData, ExamPaperFormDialog } from './exam-paper-form.dialog';
import { ExamReasonData, ExamReasonDialog } from './exam-reason.dialog';

/**
 * One exam term (EDP-36, results in EDP-37): its papers with their mark sheets, adding a paper, and the publishing of
 * the term once every paper is approved. Each action is checked by the server; the buttons follow the signed-in user's rights.
 */
@Component({
  selector: 'app-exam-term-detail-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    CalendarDatePipe,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-term-detail.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamTermDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly termsClient = inject(ExamTermsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly lookups = inject(AcademicsLookups);
  private readonly rights = inject(RightsService);

  protected readonly termId = this.route.snapshot.paramMap.get('termId') ?? '';

  protected readonly term = signal<ExamTermDto | null>(null);
  protected readonly sheets = signal<readonly MarkSheetSummaryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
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

  protected openPaper(): void {
    this.dialog
      .open<ExamPaperFormDialog, ExamPaperFormData, boolean>(ExamPaperFormDialog, { ...FORM_DIALOG, data: { examTermId: this.termId } })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.load());
  }

  protected confirmPublish(): void {
    this.confirmation
      .ask({
        kind: 'question',
        title: $localize`:@@examTerms.publishTitle:Publish these results?`,
        item: this.term()?.name,
        message: $localize`:@@examTerms.publishMessage:Students and parents see the results at once.`,
        confirmLabel: $localize`:@@examTerms.publish:Publish results`,
      })
      .pipe(filter(Boolean))
      .subscribe(() => this.publish());
  }

  /** Publishes the term once every paper is approved (EDP-37). The server refuses it otherwise, and says why. */
  private publish(): void {
    this.busy.set(true);
    this.errors.set([]);
    this.termsClient.publishExamTerm(this.termId).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@examTerms.published:Results published.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Takes the published results back with a reason, so a mark can be corrected (EDP-37). */
  protected openTakeBack(): void {
    const data: ExamReasonData = {
      heading: this.takeBackLabel,
      hint: $localize`:@@examTerms.takeBackHint:Students and parents will not see these results until you publish them again.`,
      label: $localize`:@@examTerms.reason:Reason`,
      required: $localize`:@@examTerms.reasonRequired:Enter the reason.`,
      send: (reason) => this.termsClient.unpublishExamTerm(this.termId, new UnpublishExamTermCommand({ examTermId: this.termId, reason })),
    };
    this.dialog
      .open<ExamReasonDialog, ExamReasonData, boolean>(ExamReasonDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => {
        this.toast.success($localize`:@@examTerms.takenBack:Results taken back.`);
        this.load();
      });
  }
}
