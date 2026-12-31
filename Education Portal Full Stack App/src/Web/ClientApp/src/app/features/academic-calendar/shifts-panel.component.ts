import { ChangeDetectionStrategy, Component, computed, inject, input, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { filter, Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, IShiftDto, ModuleCode, ShiftDto, ShiftsClient } from '../../web-api-client';
import { fromApiTime } from './academic-calendar.logic';
import { ShiftFormData, ShiftFormDialog } from './shift-form.dialog';

/** A shift as the table shows it, with its campus name. */
interface ShiftRow extends IShiftDto {
  readonly campusName: string;
}

/**
 * The shifts of each campus (morning, evening), with their start and end times. A shift belongs to one campus; its name is
 * unique in that campus.
 */
@Component({
  selector: 'app-shifts-panel',
  imports: [
    MatButtonModule,
    MatCardModule,
    AppIconComponent,
    CampusFilterComponent,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shifts-panel.component.html',
  styleUrl: './academic-calendar.page.scss',
})
export class ShiftsPanelComponent {
  private readonly client = inject(ShiftsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  /** What the user may do here; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Edit));
  protected readonly canDelete = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Delete));

  /** The school's campuses, loaded once by the page. */
  readonly campuses = input.required<readonly CampusOption[]>();

  readonly shifts = signal<readonly ShiftDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  readonly selectedCampusId = signal<string | null>(null);

  protected readonly rows = computed<readonly ShiftRow[]>(() => {
    const names = new Map(this.campuses().map((campus) => [campus.id, campus.name]));
    const campus = this.selectedCampusId();
    return (this.shifts() ?? [])
      .filter((shift) => campus === null || shift.campusId === campus)
      .map((shift) => ({ ...shift, campusName: names.get(shift.campusId) ?? '' }));
  });

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<ShiftRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<ShiftRow>[]>(() => [
    { key: 'campus', filter: true, header: $localize`:@@academicCalendar.colCampus:Campus`, valueFn: (s) => s.campusName },
    { key: 'name', header: $localize`:@@academicCalendar.colShift:Shift`, valueFn: (s) => s.name },
    { key: 'start', header: $localize`:@@academicCalendar.colStarts:Starts`, valueFn: (s) => fromApiTime(s.startTime) },
    { key: 'end', header: $localize`:@@academicCalendar.colEnds:Ends`, valueFn: (s) => fromApiTime(s.endTime) },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  load(): void {
    this.loadError.set(null);
    this.client.getShifts(undefined, undefined).subscribe({
      next: (shifts) => this.shifts.set(shifts),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Opens the form to add a shift, or to edit `shift`. */
  openForm(shift: IShiftDto | null): void {
    const campuses = this.campuses();
    const campusId = this.selectedCampusId() ?? (campuses.length === 1 ? campuses[0].id : '');
    const data: ShiftFormData = { campuses, campusId, shift };
    this.dialog
      .open(ShiftFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.load());
  }

  confirmDelete(shift: IShiftDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@academicCalendar.deleteShiftTitle:Delete this shift?`,
      item: shift.name,
      message: $localize`:@@academicCalendar.deleteShiftMessage:The shift is removed from its campus.`,
      confirmLabel: $localize`:@@academicCalendar.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.run(this.client.deleteShift(undefined, shift.id), $localize`:@@academicCalendar.shiftDeleted:Shift deleted.`);
      }
    });
  }

  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected editShiftAria(name: string): string {
    return $localize`:@@academicCalendar.editShift:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteShiftAria(name: string): string {
    return $localize`:@@academicCalendar.deleteShift:Delete ${name}:INTERPOLATION:`;
  }
}
