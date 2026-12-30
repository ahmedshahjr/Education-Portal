import { ChangeDetectionStrategy, Component, computed, input, output, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatSelectModule } from '@angular/material/select';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { AssignmentDto } from '../../web-api-client';
import { distinctValues, filterAssignments, gradeSectionLabel, HomeworkStatusFilter } from './homework-assignments.logic';
import { homeworkModeLabel } from './homework-mode-label';

/** The homework published to a course, with its filters and row actions (EDP-61). */
@Component({
  selector: 'app-homework-list',
  imports: [MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatMenuModule, MatSelectModule, DataTableComponent],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-list.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkListComponent {
  /** The homework listed, or null while it is loading. */
  readonly list = input.required<readonly AssignmentDto[] | null>();
  readonly error = input.required<string | null>();
  /** True when no course is chosen, so the list holds only the newest homework of every course. */
  readonly allCourses = input.required<boolean>();

  readonly gradingRequested = output<AssignmentDto>();
  readonly editRequested = output<AssignmentDto>();
  readonly closeRequested = output<AssignmentDto>();
  readonly archiveRequested = output<AssignmentDto>();

  /** The list filters: status and the due-date range, applied to the loaded list. */
  protected readonly statusFilter = signal<HomeworkStatusFilter>('all');
  protected readonly dueFrom = signal('');
  protected readonly dueTo = signal('');
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly campusFilter = signal('');
  protected readonly gradeSectionFilter = signal('');
  protected readonly subjectFilter = signal('');
  protected readonly visibleRows = computed(() =>
    filterAssignments(this.list() ?? [], {
      status: this.statusFilter(),
      dueFrom: this.dueFrom(),
      dueTo: this.dueTo(),
      campus: this.campusFilter(),
      gradeSection: this.gradeSectionFilter(),
      subject: this.subjectFilter(),
    })
  );
  /** The choices of each list filter, taken from the homework the teacher can see. */
  protected readonly campusChoices = computed(() => distinctValues(this.list() ?? [], (a) => a.campusName));
  protected readonly gradeSectionChoices = computed(() => distinctValues(this.list() ?? [], gradeSectionLabel));
  protected readonly subjectChoices = computed(() => distinctValues(this.list() ?? [], (a) => a.courseName));
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<AssignmentDto>>>('actionsCell');
  /** Status and actions stay in view while a wide table scrolls (EDP-61). Computed, as the actions cell comes from the template. */
  protected readonly columns = computed<DataTableColumn<AssignmentDto>[]>(() => [
    { key: 'title', header: $localize`:@@homework.colTitle:Title`, valueFn: (a) => a.title },
    { key: 'courseName', header: $localize`:@@homework.colSubject:Subject`, valueFn: (a) => a.courseName },
    { key: 'gradeSection', header: $localize`:@@homework.colGradeSection:Grade / Section`, valueFn: (a) => [a.classLevel, a.sectionNames].filter(Boolean).join(' / ') },
    { key: 'teacherName', header: $localize`:@@homework.colTeacher:Teacher`, valueFn: (a) => a.teacherName },
    { key: 'campusName', header: $localize`:@@homework.colCampus:Campus`, valueFn: (a) => a.campusName },
    { key: 'publishedAt', header: $localize`:@@homework.colPublished:Published`, valueFn: (a) => new Date(a.publishedAt).toLocaleString() },
    { key: 'dueAt', header: $localize`:@@homework.colDue:Due`, valueFn: (a) => new Date(a.dueAt).toLocaleString() },
    { key: 'mode', header: $localize`:@@homework.colMode:Submission`, valueFn: (a) => homeworkModeLabel(a.submissionMode) },
    { key: 'maxMarks', header: $localize`:@@homework.colMaxMarks:Max marks`, valueFn: (a) => a.maxMarks ?? '' },
    { key: 'submitted', header: $localize`:@@homework.colSubmittedCount:Submitted`, valueFn: (a) => `${a.submittedCount} / ${a.rosterCount}` },
    { key: 'status', header: $localize`:@@homework.colStatus:Status`, valueFn: (a) => (a.isClosed ? $localize`:@@homework.statusClosed:Closed` : $localize`:@@homework.statusOpen:Open`), stickyEnd: true },
    { key: 'actions', header: $localize`:@@homework.colActions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);
}
