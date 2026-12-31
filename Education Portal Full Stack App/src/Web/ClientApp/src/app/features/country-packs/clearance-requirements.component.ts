import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { ClearanceRequirementDto, CountryPacksClient, NonTeachingDepartment, StaffTrack } from '../../web-api-client';
import { ClearanceRequirementData, ClearanceRequirementDialog } from './clearance-requirement.dialog';
import { clearanceTypeLabel, departmentLabel, trackLabel } from '../staff/staff.logic';

/** A requirement as the table shows it. */
interface RequirementRow {
  readonly id: string;
  readonly type: string;
  readonly track: string;
  readonly department: string;
}

/**
 * The clearances a country pack requires of staff (EDP-53): the master tenant lists, adds and removes them. The staff
 * compliance gates read this list, so an empty list requires nothing.
 */
@Component({
  selector: 'app-clearance-requirements',
  imports: [
    MatButtonModule,
    MatCardModule,
    AppIconComponent,
    DataTableComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './clearance-requirements.component.html',
  styleUrl: './clearance-requirements.component.css',
})
export class ClearanceRequirementsComponent {
  private readonly client = inject(CountryPacksClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);

  /** The country pack's code. */
  readonly code = input.required<string>();

  protected readonly requirements = signal<readonly ClearanceRequirementDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<RequirementRow>>>('actionsCell');

  protected readonly rows = computed<readonly RequirementRow[]>(() =>
    (this.requirements() ?? []).map((item) => ({
      id: item.id,
      type: clearanceTypeLabel(item.type),
      track: item.track ? trackLabel(item.track as unknown as StaffTrack) : $localize`:@@countryPackClearances.allStaff:All staff`,
      department: item.department ? departmentLabel(item.department as unknown as NonTeachingDepartment) : '',
    })),
  );

  protected readonly columns = computed<DataTableColumn<RequirementRow>[]>(() => [
    { key: 'type', filter: true, header: $localize`:@@countryPackClearances.colType:Clearance`, valueFn: (row) => row.type },
    { key: 'track', filter: true, header: $localize`:@@countryPackClearances.colTrack:Staff track`, valueFn: (row) => row.track },
    { key: 'department', filter: true, header: $localize`:@@countryPackClearances.colDepartment:Department`, valueFn: (row) => row.department },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    effect(() => this.load(this.code()));
  }

  protected reload(): void {
    this.load(this.code());
  }

  protected add(): void {
    const data: ClearanceRequirementData = { code: this.code(), requirements: this.requirements() ?? [] };
    this.dialog
      .open<ClearanceRequirementDialog, ClearanceRequirementData, boolean>(ClearanceRequirementDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.reload();
        }
      });
  }

  /** Asks first: the staff compliance gates stop checking a removed clearance at once. */
  protected confirmRemove(row: RequirementRow): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@countryPackClearances.removeTitle:Remove this required clearance?`,
      item: row.type,
      message: $localize`:@@countryPackClearances.removeMessage:Schools in this country stop requiring it. Clearances already recorded for staff are kept.`,
      confirmLabel: $localize`:@@countryPackClearances.remove:Remove`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed !== true) {
        return;
      }
      this.busy.set(true);
      this.client.removeClearanceRequirement(this.code(), row.id).subscribe({
        next: () => {
          this.busy.set(false);
          this.toast.success($localize`:@@countryPackClearances.removed:Required clearance removed.`);
          this.reload();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
    });
  }

  protected removeAria(type: string): string {
    return $localize`:@@countryPackClearances.removeAria:Remove ${type}:clearance:`;
  }

  private load(code: string): void {
    this.loadError.set(null);
    this.client.getClearanceRequirements(code).subscribe({
      next: (requirements) => this.requirements.set(requirements),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
