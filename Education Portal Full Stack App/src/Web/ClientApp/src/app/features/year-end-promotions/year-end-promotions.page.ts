import { ChangeDetectionStrategy, Component, computed, inject, signal, WritableSignal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ToastService } from '../../shared/services/toast.service';
import { trackByStudent } from '../../shared/models/track-by-student';
import { classLevelLabel } from '../school-page/school-page.labels';
import {
  CampusesClient,
  ClassOfferingDto,
  ClassOfferingsClient,
  ClassSectionDto,
  EnrolmentsClient,
  EnrolmentStatus,
  FinalExamResult,
  PromoteStudentsCommand,
  PromotionDecision,
  PromotionDecisionItem,
  PromotionResultDto,
  SectionsClient,
} from '../../web-api-client';
import {
  choiceCounts,
  PROMOTION_CHOICES,
  PromotionChoice,
  repeatClassMissing,
  suggestedChoice,
  targetProblem,
} from './year-end-promotions.logic';

/** One student of the source class with the choice the screen will send. */
interface PromotionRow {
  readonly studentId: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly rollNumber: string;
  readonly choice: PromotionChoice;
  readonly finalResult: FinalExamResult;
  readonly status: EnrolmentStatus;
}

/**
 * Year-end promotion (EDP-38): pick the class the students leave, the next-year class they join, and (optionally) the class for
 * repeaters. Each active student gets a choice; graduated, completed and other students are not offered. Needs the Academic setup
 * and Exams rights; the server checks them again.
 */
@Component({
  selector: 'app-year-end-promotions-page',
  imports: [MatTableModule, PageHeaderComponent, MatCardModule, MatCheckboxModule, MatFormFieldModule, MatSelectModule, MatButtonModule],
  templateUrl: './year-end-promotions.page.html',
  styleUrl: './year-end-promotions.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class YearEndPromotionsPage {
  protected readonly trackByStudent = trackByStudent;
  private readonly offerings = inject(ClassOfferingsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly enrolments = inject(EnrolmentsClient);
  private readonly toast = inject(ToastService);
  private readonly sectionsClient = inject(SectionsClient);

  protected readonly pageTitle = $localize`:@@yearEnd.title:Year-end promotion`;
  protected readonly choices = PROMOTION_CHOICES;
  protected readonly classes = signal<readonly ClassOfferingDto[]>([]);
  /** The campus and source academic-year filters for the class the students leave (EDP-38). */
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly campusFilter = signal<string | null>(null);
  protected readonly yearFilter = signal<string | null>(null);
  protected readonly sourceClasses = computed(() =>
    this.classes().filter(
      (c) =>
        (this.campusFilter() === null || c.campusId === this.campusFilter()) &&
        (this.yearFilter() === null || c.academicYear === this.yearFilter()),
    ),
  );
  protected readonly academicYears = computed(() =>
    [...new Set(this.classes().map((c) => c.academicYear))].sort((a, b) => a.localeCompare(b)),
  );
  protected readonly sourceId = signal<string | null>(null);
  protected readonly promoteToId = signal<string | null>(null);
  protected readonly repeatInId = signal<string | null>(null);
  /** The active students of the class the students leave. */
  private readonly classRows = signal<readonly PromotionRow[]>([]);
  protected readonly sourceSections = signal<readonly ClassSectionDto[]>([]);
  protected readonly promoteToSections = signal<readonly ClassSectionDto[]>([]);
  protected readonly repeatInSections = signal<readonly ClassSectionDto[]>([]);
  /** Narrows the students to one section of the source class; <c>null</c> lists the whole class. */
  protected readonly sourceSectionId = signal<string | null>(null);
  protected readonly promoteToSectionId = signal<string | null>(null);
  protected readonly repeatInSectionId = signal<string | null>(null);
  /** The students shown, and the only ones the promotion decides. */
  protected readonly rows = computed(() => {
    const section = this.sourceSections().find((s) => s.id === this.sourceSectionId());
    return section ? this.classRows().filter((r) => section.studentIds.includes(r.studentId)) : this.classRows();
  });
  /** Whether the source academic year becomes read only when the promotion is saved (EDP-38). */
  protected readonly closeSourceYear = signal(false);
  protected readonly result = signal<PromotionResultDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly source = computed(() => this.classes().find((c) => c.id === this.sourceId()));
  protected readonly promoteTo = computed(() => this.classes().find((c) => c.id === this.promoteToId()));
  protected readonly repeatIn = computed(() => this.classes().find((c) => c.id === this.repeatInId()));
  protected readonly targetError = computed(() => targetProblem(this.source(), this.promoteTo()));
  protected readonly repeatMissing = computed(() =>
    repeatClassMissing(this.rows().map((r) => r.choice), this.repeatInId()),
  );
  protected readonly counts = computed(() => choiceCounts(this.rows().map((r) => r.choice)));
  protected readonly pendingCount = computed(() => this.rows().filter((r) => r.finalResult === FinalExamResult.Pending).length);
  /** Seats taken and seats in the next-year class, for the summary (EDP-38). */
  protected readonly seatUse = computed(() => {
    const target = this.promoteTo();
    return target ? { taken: target.seatsTotal - target.seatsAvailable, total: target.seatsTotal } : null;
  });
  protected readonly canSubmit = computed(
    () =>
      this.sourceId() !== null &&
      this.promoteToId() !== null &&
      this.targetError() === null &&
      !this.repeatMissing() &&
      this.rows().length > 0,
  );

  constructor() {
    this.loadClasses();
  }

  protected loadClasses(): void {
    this.loadError.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (list) => this.campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name }))),
      error: () => this.campuses.set([]),
    });
    this.offerings.getClassOfferings(undefined).subscribe({
      next: (list) => this.classes.set(list),
      error: (error: unknown) => this.loadError.set(problemMessages(error).join(' ')),
    });
  }

  protected chooseSource(id: string | null): void {
    this.sourceId.set(id);
    this.sourceSectionId.set(null);
    this.result.set(null);
    this.loadSections(id, this.sourceSections);
    this.loadStudents(id);
  }

  protected choosePromoteTo(id: string | null): void {
    this.promoteToId.set(id);
    this.promoteToSectionId.set(null);
    this.loadSections(id, this.promoteToSections);
  }

  protected chooseRepeatIn(id: string | null): void {
    this.repeatInId.set(id);
    this.repeatInSectionId.set(null);
    this.loadSections(id, this.repeatInSections);
  }

  private loadSections(classId: string | null, into: WritableSignal<readonly ClassSectionDto[]>): void {
    into.set([]);
    if (classId === null) {
      return;
    }
    this.sectionsClient.getClassSections(classId).subscribe({
      next: (sections) => into.set(sections),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private loadStudents(id: string | null): void {
    this.classRows.set([]);
    if (id === null) {
      return;
    }
    this.enrolments.getClassEnrolments(id).subscribe({
      next: (list) =>
        this.classRows.set(
          list
            .filter((e) => e.status === EnrolmentStatus.Active)
            .map((e) => ({
              studentId: e.studentId,
              firstName: e.firstName,
              lastName: e.lastName,
              rollNumber: e.rollNumber ?? '',
              choice: suggestedChoice(e.finalResult),
              finalResult: e.finalResult,
              status: e.status,
            })),
        ),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected setChoice(studentId: string, choice: PromotionChoice): void {
    this.classRows.update((rows) => rows.map((r) => (r.studentId === studentId ? { ...r, choice } : r)));
  }

  protected submit(): void {
    if (!this.canSubmit()) {
      return;
    }
    const decisions = this.rows().map(
      (r) => new PromotionDecisionItem({ studentId: r.studentId, decision: PromotionDecision[r.choice] }),
    );
    const command = new PromoteStudentsCommand({
      sourceClassOfferingId: this.sourceId()!,
      promoteToClassOfferingId: this.promoteToId()!,
      repeatInClassOfferingId: this.repeatInId() ?? undefined,
      promoteToSectionId: this.promoteToSectionId() ?? undefined,
      repeatInSectionId: this.repeatInSectionId() ?? undefined,
      decisions,
      closeSourceYear: this.closeSourceYear(),
    });
    this.enrolments.promoteStudents(command).subscribe({
      next: (summary) => {
        this.result.set(summary);
        this.toast.success($localize`:@@yearEnd.done:Promotion done.`);
        this.loadSections(this.sourceId(), this.sourceSections);
        this.loadStudents(this.sourceId());
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** The label of a student's result over the approved papers of the class (EDP-38). */
  protected resultLabel(result: FinalExamResult): string {
    switch (result) {
      case FinalExamResult.Pass:
        return $localize`:@@yearEnd.resultPass:Pass`;
      case FinalExamResult.Fail:
        return $localize`:@@yearEnd.resultFail:Fail`;
      default:
        return $localize`:@@yearEnd.resultPending:Pending`;
    }
  }

  /** The label of an enrolment's status. The screen lists active enrolments only. */
  protected statusLabel(status: EnrolmentStatus): string {
    switch (status) {
      case EnrolmentStatus.Active:
        return $localize`:@@yearEnd.statusActive:Active`;
      case EnrolmentStatus.Completed:
        return $localize`:@@yearEnd.statusCompleted:Completed`;
      case EnrolmentStatus.Graduated:
        return $localize`:@@yearEnd.statusGraduated:Graduated`;
      default:
        return '';
    }
  }

  /** The class a student lands in with this decision: the next-year class, the repeat class, or none when they graduate. */
  protected targetLabel(choice: PromotionChoice): string {
    if (choice === 'Promote') {
      return this.placeLabel(this.promoteTo(), this.promoteToSections().find((s) => s.id === this.promoteToSectionId()));
    }
    if (choice === 'Repeat') {
      return this.placeLabel(this.repeatIn(), this.repeatInSections().find((s) => s.id === this.repeatInSectionId()));
    }
    return '';
  }

  /** The class and section a student is in now. */
  protected currentLabel(studentId: string): string {
    return this.placeLabel(this.source(), this.sourceSections().find((s) => s.studentIds.includes(studentId)));
  }

  private placeLabel(offering: ClassOfferingDto | undefined, section: ClassSectionDto | undefined): string {
    if (!offering) {
      return '';
    }
    return section ? `${this.classLabel(offering)} · ${section.name}` : this.classLabel(offering);
  }

  protected classLabel(offering: ClassOfferingDto): string {
    return `${offering.academicYear} · ${classLevelLabel(offering.level)}`;
  }

  protected choiceLabel(choice: PromotionChoice): string {
    if (choice === 'Promote') {
      return $localize`:@@yearEnd.choicePromote:Promote`;
    }
    if (choice === 'Repeat') {
      return $localize`:@@yearEnd.choiceRepeat:Repeat`;
    }
    return $localize`:@@yearEnd.choiceGraduate:Graduate`;
  }
}
