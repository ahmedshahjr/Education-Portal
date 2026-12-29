import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusDto,
  CampusesClient,
  AccessRight,
  CreateExamTermCommand,
  ExamTermDto,
  ExamTermsClient,
  GradingScaleDto,
  GradingScalesClient,
} from '../../web-api-client';
import { academicYearsOf } from '../exam-reports/exam-reports.logic';
import { termStatusLabel, termStatusTone } from './exam-labels';
import { ACADEMIC_YEAR_MAX_LENGTH, EXAM_TERM_NAME_MAX_LENGTH, filterTerms, TermFilter } from './exam-terms.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

/**
 * The exam terms of the school (EDP-36): a term groups the papers of one examination (for example "Mid-term 2026") for a campus,
 * with the grading scale its marks are read with. A term opens its papers and mark sheets; the server checks every choice again.
 */
@Component({
  selector: 'app-exam-terms-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-terms.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamTermsPage implements OnInit {
  private readonly termsClient = inject(ExamTermsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly scalesClient = inject(GradingScalesClient);
  private readonly toast = inject(ToastService);

  protected readonly rights = inject(RightsService);
  protected readonly modules = MODULE_CODES;
  protected readonly access = AccessRight;

  protected readonly nameMax = EXAM_TERM_NAME_MAX_LENGTH;
  protected readonly yearMax = ACADEMIC_YEAR_MAX_LENGTH;

  protected readonly terms = signal<readonly ExamTermDto[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly scales = signal<readonly GradingScaleDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly adding = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly filter = signal<TermFilter>({ campusId: requestedCampusId() ?? '', academicYear: '', status: '' });
  protected readonly rows = computed(() => filterTerms(this.terms() ?? [], this.filter()));
  protected readonly years = computed(() => academicYearsOf(this.terms() ?? []));
  /** The campuses of the listed terms, so the filter works without the right to read the campus list. */
  protected readonly termCampuses = computed(() => [...new Map((this.terms() ?? []).map((t) => [t.campusId, t.campusName])).entries()].map(([id, name]) => ({ id, name })));

  protected readonly statusLabel = termStatusLabel;
  protected readonly statusTone = termStatusTone;
  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<ExamTermDto>>>('nameCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<ExamTermDto>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<ExamTermDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<ExamTermDto>[]>(() => [
    { key: 'name', header: $localize`:@@examTerms.colName:Name`, valueFn: (t) => t.name, cell: this.nameCell() },
    { key: 'academicYear', header: $localize`:@@examTerms.colYear:Academic year` },
    { key: 'campusName', header: $localize`:@@examTerms.colCampus:Campus` },
    { key: 'gradingScaleName', header: $localize`:@@examTerms.colScale:Grading scale` },
    { key: 'approved', header: $localize`:@@examTerms.colApproved:Approved mark sheets`, valueFn: (t) => `${t.approvedCount}/${t.paperCount}` },
    { key: 'status', header: $localize`:@@examTerms.colStatus:Status`, valueFn: termStatusLabel, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(EXAM_TERM_NAME_MAX_LENGTH)]],
    academicYear: ['', [Validators.required, Validators.maxLength(ACADEMIC_YEAR_MAX_LENGTH)]],
    campusId: ['', Validators.required],
    gradingScaleId: ['', Validators.required],
  });

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.loadError.set(null);
    this.termsClient.getExamTerms(undefined).subscribe({
      next: (terms) => this.terms.set(terms),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.campusesClient.getCampuses().subscribe({ next: (rows) => this.campuses.set(rows), error: () => this.campuses.set([]) });
    this.scalesClient.getGradingScales().subscribe({ next: (rows) => this.scales.set(rows), error: () => this.scales.set([]) });
  }

  protected narrow(change: Partial<TermFilter>): void {
    this.filter.update((current) => ({ ...current, ...change }));
  }

  protected openLabel(term: ExamTermDto): string {
    return $localize`:@@examTerms.openTerm:Open ${term.name}:INTERPOLATION:`;
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.form.reset({ name: '', academicYear: '', campusId: '', gradingScaleId: '' });
    this.adding.set(true);
  }

  protected cancelAdd(): void {
    this.adding.set(false);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.termsClient
      .createExamTerm(
        new CreateExamTermCommand({
          name: value.name.trim(),
          academicYear: value.academicYear.trim(),
          campusId: value.campusId,
          gradingScaleId: value.gradingScaleId,
        })
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.adding.set(false);
          this.toast.success($localize`:@@examTerms.created:Exam term created.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
