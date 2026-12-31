import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { filter, Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AcademicYearsClient, AcademicYearStatus, ModuleCode } from '../../web-api-client';
import { labelOf, yearStatusOptions } from './academic-calendar.labels';
import { AcademicYearFormDialog } from './academic-year-form.dialog';
import { TermRow, toYearRow, YearRow } from './academic-year.rows';
import { TermFormData, TermFormDialog } from './term-form.dialog';

/**
 * The school's academic years and their terms. One year is the current one; a closed year can no longer be changed. A row
 * opens the year's terms below the table. The server checks every rule again (no overlapping years or terms, a term inside
 * its year, one current year).
 */
@Component({
  selector: 'app-academic-years-panel',
  imports: [
    CalendarDatePipe,
    MatButtonModule,
    MatCardModule,
    AppIconComponent,
    DataTableComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './academic-years-panel.component.html',
  styleUrl: './academic-calendar.page.scss',
})
export class AcademicYearsPanelComponent {
  private readonly client = inject(AcademicYearsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  /** What the user may do here; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Edit));
  protected readonly canDelete = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Delete));

  readonly years = signal<readonly YearRow[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** The year whose terms are shown below the table. */
  readonly selectedYearId = signal<string | null>(null);

  protected readonly statuses = yearStatusOptions();
  protected readonly closed = AcademicYearStatus.Closed;

  readonly selectedYear = computed(() => this.years()?.find((year) => year.id === this.selectedYearId()) ?? null);

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<YearRow>>>('nameCell');
  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<YearRow>>>('statusCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<YearRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<YearRow>[]>(() => [
    { key: 'name', header: $localize`:@@academicCalendar.colYear:Academic year`, valueFn: (y) => y.name, cell: this.nameCell() },
    { key: 'terms', header: $localize`:@@academicCalendar.colTerms:Terms`, valueFn: (y) => y.terms.length },
    { key: 'status', filter: true, header: $localize`:@@academicCalendar.colStatus:Status`, valueFn: (y) => this.statusLabel(y.status), cell: this.statusCell() },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  load(): void {
    this.loadError.set(null);
    this.client.getAcademicYears(undefined).subscribe({
      next: (years) => this.years.set(years.map(toYearRow)),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected statusLabel(status: AcademicYearStatus): string {
    return labelOf(this.statuses, status);
  }

  selectYear(year: YearRow): void {
    this.selectedYearId.set(year.id);
  }

  /** Opens the form to add a year, or to edit `year`. */
  openYear(year: YearRow | null): void {
    this.whenSaved(this.dialog.open(AcademicYearFormDialog, { ...FORM_DIALOG, data: year }));
  }

  /** Opens the form to add a term to the chosen year, or to edit `term`. */
  openTerm(year: YearRow, term: TermRow | null): void {
    const data: TermFormData = { year, term };
    this.whenSaved(this.dialog.open(TermFormDialog, { ...FORM_DIALOG, data }));
  }

  private whenSaved(form: MatDialogRef<unknown, boolean>): void {
    form.afterClosed().pipe(filter(Boolean)).subscribe(() => this.load());
  }

  makeCurrent(year: YearRow): void {
    this.run(
      this.client.setCurrentAcademicYear(undefined, year.id),
      $localize`:@@academicCalendar.yearMadeCurrent:This is now the current academic year.`
    );
  }

  confirmDeleteYear(year: YearRow): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@academicCalendar.deleteYearTitle:Delete this academic year?`,
      item: year.name,
      message: $localize`:@@academicCalendar.deleteYearMessage:A year that still has terms cannot be deleted; delete its terms first.`,
      confirmLabel: $localize`:@@academicCalendar.delete:Delete`,
    };
    this.confirm(data, () =>
      this.run(this.client.deleteAcademicYear(undefined, year.id), $localize`:@@academicCalendar.yearDeleted:Academic year deleted.`, () => {
        if (this.selectedYearId() === year.id) {
          this.selectedYearId.set(null);
        }
      })
    );
  }

  confirmDeleteTerm(term: TermRow): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@academicCalendar.deleteTermTitle:Delete this term?`,
      item: term.name,
      message: $localize`:@@academicCalendar.deleteTermMessage:The term is removed from the academic year.`,
      confirmLabel: $localize`:@@academicCalendar.delete:Delete`,
    };
    this.confirm(data, () =>
      this.run(this.client.deleteTerm(undefined, term.id), $localize`:@@academicCalendar.termDeleted:Term deleted.`)
    );
  }

  private confirm(data: ConfirmDialogData, then: () => void): void {
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        then();
      }
    });
  }

  private run(request: Observable<unknown>, done: string, after?: () => void): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        after?.();
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected editTermAria(name: string): string {
    return $localize`:@@academicCalendar.editTerm:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteTermAria(name: string): string {
    return $localize`:@@academicCalendar.deleteTerm:Delete ${name}:INTERPOLATION:`;
  }

  protected makeCurrentAria(name: string): string {
    return $localize`:@@academicCalendar.makeCurrentAria:Make ${name}:INTERPOLATION: current`;
  }

  protected editYearAria(name: string): string {
    return $localize`:@@academicCalendar.editYear:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteYearAria(name: string): string {
    return $localize`:@@academicCalendar.deleteYear:Delete ${name}:INTERPOLATION:`;
  }
}
