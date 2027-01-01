import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { AccessRight, AssignmentDto, CourseDto, ModuleCode } from '../../web-api-client';
import { filterByDueDate } from './homework-assignments.logic';
import { homeworkModeLabel } from './homework-mode-label';

/** The homework published to a course, with its due-date range and row actions (EDP-61). */
@Component({
  selector: 'app-homework-list',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatMenuModule,
    MatSelectModule,
    AppIconComponent,
    DataTableComponent,
    EmptyStateComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-list.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkListComponent {
  private readonly rights = inject(RightsService);

  /** The homework listed, or null while it is loading. */
  readonly list = input.required<readonly AssignmentDto[] | null>();
  readonly error = input.required<string | null>();
  /** The courses the list can be narrowed to. */
  readonly courses = input.required<readonly CourseDto[]>();
  /** The course listed, or empty when the list holds only the newest homework of every course. */
  readonly courseId = input.required<string>();

  readonly courseChosen = output<string>();
  readonly gradingRequested = output<AssignmentDto>();
  readonly editRequested = output<AssignmentDto>();
  readonly closeRequested = output<AssignmentDto>();
  readonly archiveRequested = output<AssignmentDto>();
  readonly retryRequested = output<void>();

  protected readonly canPublish = computed(() => this.rights.can(ModuleCode.Lms, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.Lms, AccessRight.Edit));

  /** The due-date range, applied to the loaded list. */
  protected readonly dueFrom = signal('');
  protected readonly dueTo = signal('');
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly visibleRows = computed(() =>
    filterByDueDate(this.list() ?? [], { dueFrom: this.dueFrom(), dueTo: this.dueTo() }),
  );
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<AssignmentDto>>>('actionsCell');
  /** Status and actions stay in view while a wide table scrolls (EDP-61). Computed, as the actions cell comes from the template. */
  protected readonly columns = computed<DataTableColumn<AssignmentDto>[]>(() => [
    { key: 'title', header: $localize`:@@homework.colTitle:Title`, valueFn: (a) => a.title },
    { key: 'courseName', filter: true, header: $localize`:@@homework.colSubject:Subject`, valueFn: (a) => a.courseName },
    { key: 'gradeSection', filter: true, header: $localize`:@@homework.colGradeSection:Grade / Section`, valueFn: (a) => [a.classLevel, a.sectionNames].filter(Boolean).join(' / ') },
    { key: 'teacherName', filter: true, header: $localize`:@@homework.colTeacher:Teacher`, valueFn: (a) => a.teacherName },
    { key: 'campusName', filter: true, header: $localize`:@@homework.colCampus:Campus`, valueFn: (a) => a.campusName },
    { key: 'publishedAt', header: $localize`:@@homework.colPublished:Published`, valueFn: (a) => new Date(a.publishedAt).toLocaleString() },
    { key: 'dueAt', header: $localize`:@@homework.colDue:Due`, valueFn: (a) => new Date(a.dueAt).toLocaleString() },
    { key: 'mode', filter: true, header: $localize`:@@homework.colMode:Submission`, valueFn: (a) => homeworkModeLabel(a.submissionMode) },
    { key: 'maxMarks', header: $localize`:@@homework.colMaxMarks:Max marks`, valueFn: (a) => a.maxMarks ?? '' },
    { key: 'submitted', header: $localize`:@@homework.colSubmittedCount:Submitted`, valueFn: (a) => `${a.submittedCount} / ${a.rosterCount}` },
    { key: 'status', filter: true, header: $localize`:@@homework.colStatus:Status`, valueFn: (a) => (a.isClosed ? $localize`:@@homework.statusClosed:Closed` : $localize`:@@homework.statusOpen:Open`), stickyEnd: true },
    { key: 'actions', header: $localize`:@@homework.colActions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  protected editAria(assignment: AssignmentDto): string {
    return $localize`:@@homework.editOf:Edit ${assignment.title}:title:`;
  }
}
