import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { filter } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import {
  CampusDto,
  CampusesClient,
  AccessRight,
  ExamTermDto,
  ExamTermsClient,
  GradingScaleDto,
  GradingScalesClient,
} from '../../web-api-client';
import { academicYearsOf } from '../exam-reports/exam-reports.logic';
import { termStatusLabel, termStatusTone } from './exam-labels';
import { ExamTermFormData, ExamTermFormDialog } from './exam-term-form.dialog';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/**
 * The exam terms of the school (EDP-36): a term groups the papers of one examination (for example "Mid-term 2026") for a campus,
 * with the grading scale its marks are read with. A term opens its papers and mark sheets; the server checks every choice again.
 */
@Component({
  selector: 'app-exam-terms-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    DataTableComponent,
    PageHeaderComponent,
    StatusBadgeComponent,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exam-terms.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamTermsPage implements OnInit {
  protected readonly fabModule = MODULE_CODES.exams;
  private readonly termsClient = inject(ExamTermsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly scalesClient = inject(GradingScalesClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly canAdd = computed(() => this.rights.can(MODULE_CODES.exams, AccessRight.Create));

  protected readonly terms = signal<readonly ExamTermDto[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly scales = signal<readonly GradingScaleDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  protected readonly campusFilter = signal(requestedCampusId() ?? '');
  protected readonly rows = computed(() => (this.terms() ?? []).filter((term) => this.campusFilter() === '' || term.campusId === this.campusFilter()));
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
    { key: 'academicYear', filter: true, header: $localize`:@@examTerms.colYear:Academic year` },
    { key: 'campusName', header: $localize`:@@examTerms.colCampus:Campus` },
    { key: 'gradingScaleName', filter: true, header: $localize`:@@examTerms.colScale:Grading scale` },
    { key: 'approved', header: $localize`:@@examTerms.colApproved:Approved mark sheets`, valueFn: (t) => `${t.approvedCount}/${t.paperCount}` },
    { key: 'status', filter: true, header: $localize`:@@examTerms.colStatus:Status`, valueFn: termStatusLabel, cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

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

  protected openLabel(term: ExamTermDto): string {
    return $localize`:@@examTerms.openTerm:Open ${term.name}:INTERPOLATION:`;
  }

  protected openForm(): void {
    const data: ExamTermFormData = { campuses: this.campuses(), scales: this.scales(), campusId: this.campusFilter() };
    this.dialog
      .open<ExamTermFormDialog, ExamTermFormData, boolean>(ExamTermFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.load());
  }
}
