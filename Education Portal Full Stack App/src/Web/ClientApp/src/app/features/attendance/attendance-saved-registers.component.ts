import { ChangeDetectionStrategy, Component, inject, input, model, OnInit, output, TemplateRef, ViewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { AttendanceRegisterSummaryDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { AttendanceAuditDialogComponent } from './attendance-audit-dialog.component';
import { correctionColumns } from './correction-columns';
import { lockColumns } from './lock-columns';
import { withReasonCell } from './reason-cell';

/** The saved registers of the section, filtered by campus, state and date, with their row actions (EDP-33). */
@Component({
  selector: 'app-attendance-saved-registers',
  imports: [
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CampusFilterComponent,
    DataTableComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-saved-registers.component.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceSavedRegistersComponent implements OnInit {
  private readonly dialog = inject(MatDialog);

  readonly rows = input.required<AttendanceRegisterSummaryDto[]>();
  readonly loading = input.required<boolean>();
  readonly campuses = input.required<readonly CampusOption[]>();
  /** A section's class and section name, from its id and the plain name from the server. */
  readonly sectionLabel = input.required<(sectionId: string, name: string) => string>();
  readonly canLock = input.required<boolean>();
  readonly campusId = model.required<string | null>();
  /** The lock filter: null shows both, true only locked, false only open. */
  readonly locked = input.required<boolean | null>();
  readonly from = input.required<string | null>();
  readonly to = input.required<string | null>();

  readonly lockedChange = output<boolean | null>();
  readonly fromChange = output<string | null>();
  readonly toChange = output<string | null>();
  readonly opened = output<AttendanceRegisterSummaryDto>();
  readonly lockRequested = output<AttendanceRegisterSummaryDto>();

  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;

  @ViewChild('savedActions', { static: true }) private readonly savedActions!: TemplateRef<DataTableCellContext<AttendanceRegisterSummaryDto>>;
  @ViewChild('reasonCell', { static: true }) private readonly reasonCell!: TemplateRef<DataTableCellContext<{ reason?: string }>>;

  protected readonly columns: DataTableColumn<AttendanceRegisterSummaryDto>[] = [
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (r) => dateKey(fromApiDate(r.date)) },
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (r) => this.sectionLabel()(r.sectionId, r.sectionName) },
    { key: 'campus', header: $localize`:@@attendance.colCampus:Campus`, valueFn: (r) => r.campusName },
    { key: 'state', header: $localize`:@@attendance.colLockState:State`, valueFn: (r) => (r.locked ? $localize`:@@attendance.stateLocked:Locked` : $localize`:@@attendance.stateOpen:Open`) },
    { key: 'markedBy', header: $localize`:@@attendance.colMarkedBy:Marked by`, valueFn: (r) => r.markedBy ?? '' },
    { key: 'present', header: $localize`:@@attendance.statusPresent:Present`, valueFn: (r) => r.counts.present },
    { key: 'absent', header: $localize`:@@attendance.statusAbsent:Absent`, valueFn: (r) => r.counts.absent },
    { key: 'late', header: $localize`:@@attendance.statusLate:Late`, valueFn: (r) => r.counts.late },
    { key: 'halfDay', header: $localize`:@@attendance.statusHalfDay:Half day`, valueFn: (r) => r.counts.halfDay },
    { key: 'excused', header: $localize`:@@attendance.statusExcused:Excused`, valueFn: (r) => r.counts.excused },
    { key: 'percent', header: $localize`:@@attendance.colPercent:Attendance %`, valueFn: (r) => r.counts.percentage ?? '' },
  ];

  ngOnInit(): void {
    this.columns.push({ key: 'actions', header: $localize`:@@attendance.colAction:Action`, sortable: false, cell: this.savedActions });
  }

  protected lockedSelected(value: string): void {
    this.lockedChange.emit(value === 'all' ? null : value === 'locked');
  }

  /** Opens the audit of one saved register: its corrections and lock changes on its day (EDP-34). */
  protected viewAudit(row: AttendanceRegisterSummaryDto): void {
    this.dialog.open(AttendanceAuditDialogComponent, {
      data: {
        sectionId: row.sectionId,
        sectionName: this.sectionLabel()(row.sectionId, row.sectionName),
        date: dateKey(fromApiDate(row.date)),
        correctionColumns: withReasonCell(correctionColumns((id, name) => this.sectionLabel()(id, name)), this.reasonCell),
        lockColumns: withReasonCell(lockColumns(), this.reasonCell),
      },
      width: 'min(960px, 96vw)',
      maxWidth: '96vw',
    });
  }
}
