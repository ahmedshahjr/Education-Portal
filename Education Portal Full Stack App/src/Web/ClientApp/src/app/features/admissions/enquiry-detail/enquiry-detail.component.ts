import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { forkJoin, Observable } from 'rxjs';
import { problemMessages } from '../../../core/http/problem-details';
import { LocalDatePipe } from '../../../core/i18n/local-date.pipe';
import { ToastService } from '../../../shared/services/toast.service';
import {
  AddEnquiryFollowUpCommand,
  AdmissionEnquiryDto,
  AdmissionsClient,
  AssessmentKind,
  AssessmentStatus,
  AssignEnquiryOfficerCommand,
  CampusVisitDto,
  ChangeEnquiryStatusCommand,
  EnquiryAssessmentDto,
  EnquiryFollowUpDto,
  EnquiryOfficerDto,
  EnquiryStatus,
  FollowUpKind,
  RecordEnquiryAssessmentResultCommand,
  RequestCampusVisitCommand,
  ScheduleEnquiryAssessmentCommand,
} from '../../../web-api-client';
import { EnquiryDocumentsComponent } from '../enquiry-documents/enquiry-documents.component';

/** The limits the server checks on a follow-up note and an interviewer's remarks, repeated here (EnquiryFollowUp, EnquiryAssessment). */
export const FOLLOW_UP_NOTE_MAX_LENGTH = 1000;
export const ASSESSMENT_REMARKS_MAX_LENGTH = 1000;

/** The open steps in the order the server allows (EnquiryStatus): an enquiry only moves forward. */
const STEPS: readonly EnquiryStatus[] = [EnquiryStatus.New, EnquiryStatus.Contacted, EnquiryStatus.VisitScheduled, EnquiryStatus.Applied, EnquiryStatus.TestScheduled];

/**
 * The detail of one admission enquiry (EDP-28): the follow-up timeline, the campus visits and the entrance assessments,
 * each with the form that adds to it. Only the server decides rights; a refused action shows its message.
 */
@Component({
  selector: 'app-enquiry-detail',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatTabsModule, LocalDatePipe, EnquiryDocumentsComponent],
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
  private readonly fb = inject(FormBuilder);

  /** The staff of the enquiry's campus, which is who the server accepts as its officer. */
  protected readonly officers = signal<readonly EnquiryOfficerDto[]>([]);

  /** The steps the enquiry can still be moved to. None once it is enrolled or closed. */
  protected readonly nextSteps = computed(() => {
    const at = STEPS.indexOf(this.enquiry().status);
    return at < 0 ? [] : STEPS.slice(at + 1);
  });

  /** An enrolled, rejected or closed enquiry takes no more follow-ups, visits or assessments (EnquiryRules on the server). */
  protected readonly finished = computed(() =>
    [EnquiryStatus.Enrolled, EnquiryStatus.Rejected, EnquiryStatus.Closed].includes(this.enquiry().status),
  );
  /** A closed or rejected enquiry takes no documents either; an enrolled child's missing documents still arrive. */
  protected readonly withdrawn = computed(() => [EnquiryStatus.Rejected, EnquiryStatus.Closed].includes(this.enquiry().status));

  protected readonly followUps = signal<readonly EnquiryFollowUpDto[]>([]);
  protected readonly visits = signal<readonly CampusVisitDto[]>([]);
  protected readonly assessments = signal<readonly EnquiryAssessmentDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly noteMax = FOLLOW_UP_NOTE_MAX_LENGTH;
  protected readonly remarksMax = ASSESSMENT_REMARKS_MAX_LENGTH;
  protected readonly followUpKinds = Object.values(FollowUpKind);
  protected readonly assessmentKinds = Object.values(AssessmentKind);

  protected readonly followUpForm = this.fb.nonNullable.group({
    kind: [FollowUpKind.Call as FollowUpKind, Validators.required],
    note: ['', [Validators.required, Validators.maxLength(FOLLOW_UP_NOTE_MAX_LENGTH)]],
    /** When to contact the family again. Optional. */
    scheduledFor: [''],
  });

  protected readonly visitForm = this.fb.nonNullable.group({
    scheduledAt: ['', Validators.required],
  });

  protected readonly assessmentForm = this.fb.nonNullable.group({
    kind: [AssessmentKind.Test as AssessmentKind, Validators.required],
    scheduledAt: ['', Validators.required],
    maxMarks: [100, [Validators.required, Validators.min(0.01)]],
  });

  protected readonly resultForm = this.fb.nonNullable.group({
    assessmentId: ['', Validators.required],
    score: [0, [Validators.required, Validators.min(0)]],
    remarks: ['', Validators.maxLength(ASSESSMENT_REMARKS_MAX_LENGTH)],
  });

  protected readonly officerForm = this.fb.nonNullable.group({
    officerId: ['', Validators.required],
  });

  /** The assessments still waiting for a result, which a result can be recorded for. */
  protected readonly scheduled = computed(() => this.assessments().filter((a) => a.status === AssessmentStatus.Scheduled));

  ngOnInit(): void {
    this.officerForm.reset({ officerId: this.enquiry().assignedOfficerId ?? '' });
    this.load();
  }

  protected assignOfficer(): void {
    if (this.officerForm.invalid) {
      this.officerForm.markAllAsTouched();
      return;
    }
    const enquiryId = this.enquiry().id;
    const command = new AssignEnquiryOfficerCommand({ enquiryId, officerId: this.officerForm.getRawValue().officerId });
    this.send(this.client.assignOfficer(enquiryId, command), () => {
      this.toast.success($localize`:@@enquiryDetail.officerSaved:Officer saved`);
      this.changed.emit();
    });
  }

  protected moveTo(status: EnquiryStatus): void {
    const enquiryId = this.enquiry().id;
    this.send(this.client.changeEnquiryStatus(enquiryId, new ChangeEnquiryStatusCommand({ enquiryId, status })), () => {
      this.toast.success($localize`:@@enquiryDetail.statusSaved:Status saved`);
      this.changed.emit();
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
    if (this.followUpForm.invalid) {
      this.followUpForm.markAllAsTouched();
      return;
    }
    const value = this.followUpForm.getRawValue();
    const command = new AddEnquiryFollowUpCommand({
      enquiryId: this.enquiry().id,
      kind: value.kind,
      note: value.note.trim(),
      scheduledFor: value.scheduledFor ? new Date(value.scheduledFor) : undefined,
    });
    this.send(this.client.addFollowUp(this.enquiry().id, command), () => {
      this.followUpForm.reset({ kind: FollowUpKind.Call, note: '', scheduledFor: '' });
      this.reloadFollowUps();
      this.changed.emit();
    });
  }

  protected requestVisit(): void {
    if (this.visitForm.invalid) {
      this.visitForm.markAllAsTouched();
      return;
    }
    const command = new RequestCampusVisitCommand({
      enquiryId: this.enquiry().id,
      campusId: this.enquiry().campusId,
      scheduledAt: new Date(this.visitForm.getRawValue().scheduledAt),
    });
    this.send(this.client.requestVisit(this.enquiry().id, command), () => {
      this.visitForm.reset({ scheduledAt: '' });
      this.reloadVisits();
    });
  }

  protected scheduleAssessment(): void {
    if (this.assessmentForm.invalid) {
      this.assessmentForm.markAllAsTouched();
      return;
    }
    const value = this.assessmentForm.getRawValue();
    const command = new ScheduleEnquiryAssessmentCommand({
      enquiryId: this.enquiry().id,
      kind: value.kind,
      scheduledAt: new Date(value.scheduledAt),
      maxMarks: value.maxMarks,
    });
    this.send(this.client.scheduleAssessment(this.enquiry().id, command), () => {
      this.assessmentForm.reset({ kind: AssessmentKind.Test, scheduledAt: '', maxMarks: 100 });
      this.reloadAssessments();
    });
  }

  protected recordResult(): void {
    if (this.resultForm.invalid) {
      this.resultForm.markAllAsTouched();
      return;
    }
    const value = this.resultForm.getRawValue();
    const assessment = this.assessments().find((a) => a.id === value.assessmentId);
    // The score can not be above the assessment's maximum marks (EnquiryAssessment.RecordResult); the form says so first.
    if (assessment && value.score > assessment.maxMarks) {
      this.errors.set([$localize`:@@enquiryDetail.scoreAboveMax:The score cannot be more than the maximum marks.`]);
      return;
    }
    const command = new RecordEnquiryAssessmentResultCommand({
      assessmentId: value.assessmentId,
      score: value.score,
      interviewerRemarks: value.remarks.trim() || undefined,
    });
    this.send(this.client.recordAssessmentResult(value.assessmentId, command), () => {
      this.resultForm.reset({ assessmentId: '', score: 0, remarks: '' });
      this.reloadAssessments();
    });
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

  private send<T>(request: Observable<T>, onDone: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        onDone();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
        this.toast.error(problem);
      },
    });
  }
}
