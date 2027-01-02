import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, ViewChild } from '@angular/core';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { AccessRight, AttendanceCorrectionDto, CampusesClient, SectionListItemDto, SectionsClient, UserDetailsClient } from '../../web-api-client';
import { AttendanceRegisterApi } from './attendance-register.api';
import { todayKey } from './attendance-register.logic';
import { correctionColumns } from './correction-columns';
import { sectionLabels } from './section-labels';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

interface Option {
  readonly id: string;
  readonly name: string;
}

/**
 * The correction audit log (EDP-34): every change made to a saved mark, with its reason, filtered by campus, section,
 * student, who changed it and the register date. Read only. The server answers only for what the user may see.
 */
@Component({
  selector: 'app-attendance-corrections-page',
  imports: [
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CampusFilterComponent,
    DataTableComponent,
    EmptyStateComponent,
    PageHeaderComponent,
    FilterBarComponent,],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-corrections.page.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceCorrectionsPage implements OnInit {
  private readonly api = inject(AttendanceRegisterApi);
  private readonly campusesClient = inject(CampusesClient);
  private readonly sectionsClient = inject(SectionsClient);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly columns: DataTableColumn<AttendanceCorrectionDto>[] = correctionColumns(
    (id, name) => this.labels().get(id) ?? name
  );

  protected readonly corrections = signal<readonly AttendanceCorrectionDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly campusOptions = signal<readonly CampusOption[]>([]);
  protected readonly sections = signal<readonly SectionListItemDto[]>([]);
  protected readonly labels = computed(() => sectionLabels(this.sections()));
  /** The students of the chosen section. Empty until a section is chosen. */
  protected readonly students = signal<readonly Option[]>([]);
  protected readonly changers = signal<readonly Option[]>([]);

  /** The filters. Null means no limit. */
  protected readonly campusId = signal<string | null>(requestedCampusId());
  protected readonly sectionId = signal<string | null>(null);
  protected readonly studentId = signal<string | null>(null);
  protected readonly changedById = signal<string | null>(null);
  protected readonly from = signal<string | null>(null);
  protected readonly to = signal<string | null>(null);

  @ViewChild('reasonCell', { static: true }) private readonly reasonCell!: TemplateRef<DataTableCellContext<AttendanceCorrectionDto>>;

  ngOnInit(): void {
    const at = this.columns.findIndex((column) => column.key === 'reason');
    this.columns[at] = { ...this.columns[at], cell: this.reasonCell };
    this.load();
    this.sectionsClient.getSections().subscribe({
      next: (list) => this.sections.set(list),
      error: () => this.sections.set([]),
    });
    // The filter lists need rights a teacher may not have; without them the calls would only be refused.
    if (this.rights.can(MODULE_CODES.campus, AccessRight.View)) {
      loadCampusOptions(this.campusesClient, this.campusOptions, () => undefined);
    }
    if (this.rights.can(MODULE_CODES.staff, AccessRight.View)) {
      this.peopleClient.getUserDetails(undefined).subscribe({
        next: (people) => this.changers.set(people.map((person) => ({ id: person.id, name: `${person.firstName} ${person.lastName}` }))),
        error: () => this.changers.set([]),
      });
    }
  }

  protected setCampus(campusId: string | null): void {
    this.campusId.set(campusId);
    this.load();
  }

  protected setSection(sectionId: string | null): void {
    this.sectionId.set(sectionId);
    this.studentId.set(null);
    this.loadStudents(sectionId);
    this.load();
  }

  protected setStudent(studentId: string | null): void {
    this.studentId.set(studentId);
    this.load();
  }

  protected setChangedBy(personId: string | null): void {
    this.changedById.set(personId);
    this.load();
  }

  protected setDate(end: 'from' | 'to', value: string): void {
    (end === 'from' ? this.from : this.to).set(value || null);
    this.load();
  }

  protected load(): void {
    this.corrections.set(null);
    this.loadError.set(null);
    this.api.listCorrections(this.sectionId(), this.from(), this.to(), this.campusId(), this.changedById(), this.studentId()).subscribe({
      next: (rows) => this.corrections.set(rows),
      error: (error: unknown) => {
        this.corrections.set([]);
        this.loadError.set(problemMessages(error)[0]);
      },
    });
  }

  /** The students come from the section's roll of today. */
  private loadStudents(sectionId: string | null): void {
    this.students.set([]);
    if (!sectionId) {
      return;
    }
    this.api.openRegister(sectionId, todayKey()).subscribe({
      next: (register) => this.students.set(register.students.map((student) => ({ id: student.studentId, name: student.name }))),
      error: () => this.students.set([]),
    });
  }
}
