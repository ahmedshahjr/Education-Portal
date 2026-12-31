import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { filter } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { AccessRight, AssessmentDto, AssessmentsClient, ModuleCode } from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { AssessmentFormData, AssessmentFormDialog } from './assessment-form.dialog';
import { ScoreFormData, ScoreFormDialog } from './score-form.dialog';

/** An assessment as the table shows it. */
interface AssessmentRow {
  readonly id: string;
  readonly name: string;
  readonly weight: string;
  readonly maximumScore: string;
}

/**
 * The assessments of a course (an exam, a quiz...) with their weight and maximum score, and the scores of students in them. The
 * weights of a course cannot add up to more than 100; the server checks that, and that the user may grade the course.
 */
@Component({
  selector: 'app-assessments-panel',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './assessments-panel.component.html',
  styleUrl: '../academics/academics.css',
})
export class AssessmentsPanelComponent implements OnInit {
  private readonly assessmentsClient = inject(AssessmentsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Exams, AccessRight.Create));
  protected readonly canGrade = computed(() => this.rights.can(ModuleCode.Exams, AccessRight.Edit));

  protected readonly courseControl = new FormControl('', { nonNullable: true });
  protected readonly courseId = signal('');
  protected readonly assessments = signal<readonly AssessmentDto[] | null>(null);
  protected readonly errors = signal<readonly string[]>([]);

  /** The assessment of the last score saved: the next score is often for the same one. */
  private lastAssessmentId = '';

  protected readonly rows = computed<readonly AssessmentRow[]>(() =>
    (this.assessments() ?? []).map((a) => ({ id: a.id, name: a.name, weight: `${a.weight}%`, maximumScore: String(a.maximumScore) }))
  );

  protected readonly columns: DataTableColumn<AssessmentRow>[] = [
    { key: 'name', header: $localize`:@@exams.colAssessment:Assessment`, valueFn: (a) => a.name },
    { key: 'weight', header: $localize`:@@exams.colWeight:Weight`, valueFn: (a) => a.weight },
    { key: 'maximum', header: $localize`:@@exams.colMaximum:Maximum score`, valueFn: (a) => a.maximumScore },
  ];

  ngOnInit(): void {
    this.lookups.loadCourses();
    this.lookups.loadStudents();
  }

  protected chooseCourse(courseId: string): void {
    this.courseId.set(courseId);
    this.errors.set([]);
    this.lastAssessmentId = '';
    this.loadAssessments();
  }

  private loadAssessments(): void {
    this.assessments.set(null);
    this.assessmentsClient.getAssessments(this.courseId()).subscribe({
      next: (assessments) => this.assessments.set(assessments),
      error: (error: unknown) => {
        this.assessments.set([]);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected openAssessment(): void {
    this.dialog
      .open<AssessmentFormDialog, AssessmentFormData, boolean>(AssessmentFormDialog, { ...FORM_DIALOG, data: { courseId: this.courseId() } })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.loadAssessments());
  }

  protected openScore(): void {
    const data: ScoreFormData = { assessments: this.assessments() ?? [], assessmentId: this.lastAssessmentId };
    this.dialog
      .open<ScoreFormDialog, ScoreFormData, string>(ScoreFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe((assessmentId) => (this.lastAssessmentId = assessmentId));
  }
}
