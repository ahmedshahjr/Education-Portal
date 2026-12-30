import { ComponentType } from '@angular/cdk/portal';
import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatTabsModule } from '@angular/material/tabs';
import { forkJoin } from 'rxjs';
import { problemMessages } from '../../../core/http/problem-details';
import { LocalDatePipe } from '../../../core/i18n/local-date.pipe';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { ConfirmationService } from '../../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../../shared/services/toast.service';
import {
  AccessRight,
  AdmissionEnquiryDto,
  AdmissionsClient,
  AssessmentStatus,
  CampusVisitDto,
  ChangeEnquiryStatusCommand,
  EnquiryAssessmentDto,
  EnquiryFollowUpDto,
  EnquiryOfficerDto,
  EnquiryStatus,
} from '../../../web-api-client';
import { EnquiryDocumentsComponent } from '../enquiry-documents/enquiry-documents.component';
import { isFinished } from '../enquiry-status';
import { EnquiryAssessmentDialog } from './enquiry-assessment.dialog';
import { EnquiryFollowUpDialog } from './enquiry-follow-up.dialog';
import { EnquiryOfficerData, EnquiryOfficerDialog } from './enquiry-officer.dialog';
import { EnquiryResultData, EnquiryResultDialog } from './enquiry-result.dialog';
import { EnquiryVisitDialog } from './enquiry-visit.dialog';

/** The open steps in the order the server allows (EnquiryStatus): an enquiry only moves forward. */
const STEPS: readonly EnquiryStatus[] = [EnquiryStatus.New, EnquiryStatus.Contacted, EnquiryStatus.VisitScheduled, EnquiryStatus.Applied, EnquiryStatus.TestScheduled];

/**
 * The detail of one admission enquiry (EDP-28): the follow-up timeline, the campus visits and the entrance assessments,
 * each with a button that adds to it for a user with the right on the enquiry's campus. The server checks every right again.
 */
@Component({
  selector: 'app-enquiry-detail',
  imports: [MatButtonModule, MatTabsModule, LocalDatePipe, EnquiryDocumentsComponent],
  templateUrl: './enquiry-detail.component.html',
  styleUrl: './enquiry-detail.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EnquiryDetailComponent implements OnInit {
  readonly enquiry = input.required<AdmissionEnquiryDto>();
  /** Tells the page the officer or status changed, so its list shows it (EDP-28). */
  readonly changed = output<void>();

  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly rights = inject(RightsService);

  /** The staff of the enquiry's campus, which is who the server accepts as its officer. */
  protected readonly officers = signal<readonly EnquiryOfficerDto[]>([]);

  /** The steps the enquiry can still be moved to. None once it is enrolled or closed. */
  protected readonly nextSteps = computed(() => {
    const at = STEPS.indexOf(this.enquiry().status);
    return at < 0 ? [] : STEPS.slice(at + 1);
  });

  /** An enrolled, rejected or closed enquiry takes no more follow-ups, visits or assessments (EnquiryRules on the server). */
  protected readonly finished = computed(() => isFinished(this.enquiry().status));
  /** The status, the officer, follow-ups, visits and results need the Edit right; scheduling an assessment needs Create. */
  protected readonly canEdit = computed(() => this.mayStill(AccessRight.Edit));
  protected readonly canSchedule = computed(() => this.mayStill(AccessRight.Create));
  /** A closed or rejected enquiry takes no documents either; an enrolled child's missing documents still arrive. */
  protected readonly withdrawn = computed(() => [EnquiryStatus.Rejected, EnquiryStatus.Closed].includes(this.enquiry().status));

  protected readonly followUps = signal<readonly EnquiryFollowUpDto[]>([]);
  protected readonly visits = signal<readonly CampusVisitDto[]>([]);
  protected readonly assessments = signal<readonly EnquiryAssessmentDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  ngOnInit(): void {
    this.load();
  }

  protected assignOfficer(): void {
    const data: EnquiryOfficerData = { enquiry: this.enquiry(), officers: this.officers() };
    this.open(EnquiryOfficerDialog, data, () => {
      this.toast.success($localize`:@@enquiryDetail.officerSaved:Officer saved`);
      this.changed.emit();
    });
  }

  /** Asks first: an enquiry only moves forward. */
  protected moveTo(status: EnquiryStatus): void {
    this.confirmation
      .ask({
        kind: 'question',
        title: $localize`:@@enquiryDetail.stepTitle:Move this enquiry on?`,
        item: this.enquiry().childName,
        message: $localize`:@@enquiryDetail.stepMessage:An enquiry only moves forward, so this step cannot be taken back.`,
        confirmLabel: this.stepLabel(status),
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.saveStatus(status);
        }
      });
  }

  private saveStatus(status: EnquiryStatus): void {
    const enquiryId = this.enquiry().id;
    this.busy.set(true);
    this.errors.set([]);
    this.client.changeEnquiryStatus(enquiryId, new ChangeEnquiryStatusCommand({ enquiryId, status })).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@enquiryDetail.statusSaved:Status saved`);
        this.changed.emit();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }

  protected stepLabel(status: EnquiryStatus): string {
    switch (status) {
      case EnquiryStatus.Contacted:
        return $localize`:@@enquiryDetail.markContacted:Mark as contacted`;
      case EnquiryStatus.VisitScheduled:
        return $localize`:@@enquiryDetail.markVisitScheduled:Mark visit as scheduled`;
      case EnquiryStatus.TestScheduled:
        return $localize`:@@enquiryDetail.markTestScheduled:Mark test as scheduled`;
      default:
        return $localize`:@@enquiryDetail.markApplied:Mark as applied`;
    }
  }

  protected addFollowUp(): void {
    this.open(EnquiryFollowUpDialog, this.enquiry(), () => {
      this.reloadFollowUps();
      this.changed.emit();
    });
  }

  protected requestVisit(): void {
    this.open(EnquiryVisitDialog, this.enquiry(), () => this.reloadVisits());
  }

  protected scheduleAssessment(): void {
    this.open(EnquiryAssessmentDialog, this.enquiry(), () => this.reloadAssessments());
  }

  /** A result is recorded once, for an assessment that is still waiting for one. */
  protected needsResult(assessment: EnquiryAssessmentDto): boolean {
    return assessment.status === AssessmentStatus.Scheduled;
  }

  protected recordResult(assessment: EnquiryAssessmentDto): void {
    const data: EnquiryResultData = { assessment, childName: this.enquiry().childName };
    this.open(EnquiryResultDialog, data, () => this.reloadAssessments());
  }

  private load(): void {
    const id = this.enquiry().id;
    forkJoin({
      followUps: this.client.getFollowUps(id),
      visits: this.client.getVisits(id),
      assessments: this.client.getEnquiryAssessments(id),
    }).subscribe({
      next: (data) => {
        this.followUps.set(data.followUps);
        this.visits.set(data.visits);
        this.assessments.set(data.assessments);
      },
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
    this.client.getOfficers(this.enquiry().campusId).subscribe({
      next: (list) => this.officers.set(list),
      error: () => this.officers.set([]),
    });
  }

  private reloadFollowUps(): void {
    this.client.getFollowUps(this.enquiry().id).subscribe((list) => this.followUps.set(list));
  }

  private reloadVisits(): void {
    this.client.getVisits(this.enquiry().id).subscribe((list) => this.visits.set(list));
  }

  private reloadAssessments(): void {
    this.client.getEnquiryAssessments(this.enquiry().id).subscribe((list) => this.assessments.set(list));
  }

  private mayStill(right: AccessRight): boolean {
    return !this.finished() && this.rights.can(MODULE_CODES.admissions, right, this.enquiry().campusId);
  }

  private open<T, D>(form: ComponentType<T>, data: D, saved: () => void): void {
    this.dialog
      .open<T, D, boolean>(form, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((done) => {
        if (done) {
          saved();
        }
      });
  }
}
