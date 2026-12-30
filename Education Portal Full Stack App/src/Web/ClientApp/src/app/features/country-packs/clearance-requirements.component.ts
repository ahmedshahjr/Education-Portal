import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, TemplateRef, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AddClearanceRequirementCommand,
  ClearanceRequirementDto,
  ClearanceType,
  CountryPacksClient,
  Department,
  NonTeachingDepartment,
  StaffTrack,
  Track,
} from '../../web-api-client';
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
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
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
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);

  /** The country pack's code. */
  readonly code = input.required<string>();

  protected readonly requirements = signal<readonly ClearanceRequirementDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly types = Object.values(ClearanceType);
  protected readonly tracks = Object.values(StaffTrack);
  protected readonly departments = Object.values(NonTeachingDepartment);
  protected readonly typeLabel = clearanceTypeLabel;
  protected readonly trackLabel = trackLabel;
  protected readonly departmentLabel = departmentLabel;

  /** Empty track or department means every staff member (or every department). */
  readonly form = this.formBuilder.nonNullable.group(
    {
      type: this.formBuilder.nonNullable.control<ClearanceType | ''>('', Validators.required),
      track: this.formBuilder.nonNullable.control<StaffTrack | ''>(''),
      department: this.formBuilder.nonNullable.control<NonTeachingDepartment | ''>({ value: '', disabled: true }),
    },
    { validators: (group) => this.duplicate(group) },
  );

  private readonly track = toSignal(this.form.controls.track.valueChanges, { initialValue: '' as StaffTrack | '' });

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
    // A department belongs to non-teaching staff only (the server's ClearanceDepartmentNeedsNonTeaching).
    effect(() => {
      const department = this.form.controls.department;
      if (this.track() === StaffTrack.NonTeaching) {
        department.enable();
      } else {
        department.reset('');
        department.disable();
      }
    });
  }

  protected reload(): void {
    this.load(this.code());
  }

  protected add(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { type, track, department } = this.form.getRawValue();
    const command = new AddClearanceRequirementCommand({
      type: type as ClearanceType,
      track: (track || undefined) as unknown as Track | undefined,
      department: (department || undefined) as unknown as Department | undefined,
    });
    this.busy.set(true);
    this.errors.set([]);
    this.client.addClearanceRequirement(this.code(), command).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset();
        this.toast.success($localize`:@@countryPackClearances.added:Required clearance added.`);
        this.reload();
      },
      error: (error: unknown) => this.fail(error),
    });
  }

  /** Asks first: the staff compliance gates stop checking a removed clearance at once. */
  protected confirmRemove(row: RequirementRow): void {
    const data: ConfirmDialogData = {
      title: $localize`:@@countryPackClearances.removeTitle:Remove this required clearance?`,
      message: $localize`:@@countryPackClearances.removeMessage:Schools in this country stop requiring it. Clearances already recorded for staff are kept.`,
      confirmLabel: $localize`:@@countryPackClearances.remove:Remove`,
    };
    this.dialog
      .open(ConfirmDialogComponent, { data, autoFocus: 'dialog' })
      .afterClosed()
      .subscribe((confirmed: boolean | undefined) => {
        if (confirmed !== true) {
          return;
        }
        this.busy.set(true);
        this.errors.set([]);
        this.client.removeClearanceRequirement(this.code(), row.id).subscribe({
          next: () => {
            this.busy.set(false);
            this.toast.success($localize`:@@countryPackClearances.removed:Required clearance removed.`);
            this.reload();
          },
          error: (error: unknown) => this.fail(error),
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

  private fail(error: unknown): void {
    this.busy.set(false);
    this.errors.set(problemMessages(error));
  }

  /** The server refuses the same clearance twice for the same track and department (ClearanceRequirementExists). */
  private duplicate(group: AbstractControl): ValidationErrors | null {
    const type = group.get('type')?.value as string;
    const track = group.get('track')?.value as string;
    const departmentControl = group.get('department');
    const department = departmentControl?.enabled ? (departmentControl.value as string) : '';
    const exists = (this.requirements() ?? []).some(
      (item) => item.type === type && (item.track ?? '') === track && (item.department ?? '') === department,
    );
    return exists ? { duplicate: true } : null;
  }
}
