import { ChangeDetectionStrategy, Component, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LocaleService } from '../../core/i18n/locale.service';
import { formatLocalDate } from '../../core/i18n/local-date.pipe';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  AuthorizeHostelOutPassCommand,
  CampusesClient,
  HostelClient,
  HostelOutPassDto,
  OutPassStatus,
  StudentsClient,
} from '../../web-api-client';
import { HostelOutPassData, HostelOutPassDialog } from './hostel-out-pass.dialog';
import { outPassStatusText } from './hostel-out-pass.logic';
import type { HostelStudentOption } from './hostel-bed.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/**
 * The out-pass screen (EDP-72, EDP-89): a boarder's leave, asked for by staff, authorized once the guardian has consented, and
 * closed when the boarder is back. Requesting needs the Create right, authorizing and closing need the Edit right; the server
 * checks each request again.
 */
@Component({
  selector: 'app-hostel-out-passes-page',
  imports: [MatButtonModule, MatCardModule, MatFormFieldModule, MatSelectModule, DataTableComponent, EmptyStateComponent, HasRightDirective,
    CreateFabComponent,
    FilterBarComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-out-passes.page.html',
  styleUrl: './hostel-out-passes.page.css',
})
export class HostelOutPassesPage implements OnInit {
  protected readonly fabModule = MODULE_CODES.hostel;
  private readonly hostel = inject(HostelClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly students = inject(StudentsClient);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);
  private readonly locale = inject(LocaleService);

  protected readonly moduleHostel = MODULE_CODES.hostel;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly statusRequested = OutPassStatus.Requested;
  protected readonly statusAuthorized = OutPassStatus.Authorized;

  readonly campuses = signal<readonly CampusOption[]>([]);
  readonly campusId = signal<string | null>(null);
  readonly statusFilter = signal<OutPassStatus | null>(null);
  readonly passes = signal<readonly HostelOutPassDto[]>([]);
  readonly studentOptions = signal<readonly HostelStudentOption[]>([]);
  readonly loading = signal(false);
  readonly statuses = [OutPassStatus.Requested, OutPassStatus.Authorized, OutPassStatus.Returned];

  protected outPassStatusLabel(status: OutPassStatus): string {
    return outPassStatusText(status);
  }

  private readonly statusCell = viewChild.required<TemplateRef<DataTableCellContext<HostelOutPassDto>>>('statusCell');
  private readonly actionCell = viewChild.required<TemplateRef<DataTableCellContext<HostelOutPassDto>>>('actionCell');
  columns: DataTableColumn<HostelOutPassDto>[] = [];

  ngOnInit(): void {
    this.columns = [
      { key: 'student', header: $localize`:@@hostel.outPass.column.student:Boarder`, valueFn: (p) => p.studentName, sortable: true },
      { key: 'room', filter: true, header: $localize`:@@hostel.outPass.column.room:Room`, valueFn: (p) => p.room ?? null },
      { key: 'guardian', header: $localize`:@@hostel.outPass.column.guardian:Guardian`, valueFn: (p) => p.guardianName },
      { key: 'reason', header: $localize`:@@hostel.outPass.column.reason:Reason`, valueFn: (p) => p.reason },
      { key: 'outAt', header: $localize`:@@hostel.outPass.column.outAt:Leaves`, valueFn: (p) => this.dateTime(p.outAt) },
      { key: 'expected', header: $localize`:@@hostel.outPass.column.expected:Expected back`, valueFn: (p) => this.dateTime(p.expectedReturnAt) },
      { key: 'status', header: $localize`:@@hostel.outPass.column.status:Status`, valueFn: (p) => outPassStatusText(p.status), cell: this.statusCell() },
      { key: 'actions', header: '', cell: this.actionCell() },
    ];
  }

  constructor() {
    loadCampusOptions(this.campusesClient, this.campuses, (id) => this.selectCampus(id));
  }

  selectCampus(id: string): void {
    this.campusId.set(id);
    this.loadStudents(id);
    this.loadPasses();
  }

  selectStatus(status: OutPassStatus | null): void {
    this.statusFilter.set(status);
    this.loadPasses();
  }

  openRequestDialog(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      return;
    }
    const data: HostelOutPassData = { campusId, students: this.studentOptions() };
    this.dialog
      .open(HostelOutPassDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved: boolean | undefined) => {
        if (saved) {
          this.loadPasses();
        }
      });
  }

  authorize(pass: HostelOutPassDto): void {
    this.confirm(
      $localize`:@@hostel.outPass.authorize.title:Authorize the out-pass?`,
      pass.studentName,
      $localize`:@@hostel.outPass.authorize.message:Confirm that the guardian has consented. The guardian gets a notice that the boarder may leave.`,
      $localize`:@@hostel.outPass.authorize.confirm:Authorize`,
      () => this.hostel.authorizeOutPass(undefined, pass.id, new AuthorizeHostelOutPassCommand({ consentGiven: true })),
    );
  }

  markReturned(pass: HostelOutPassDto): void {
    this.confirm(
      $localize`:@@hostel.outPass.return.title:Mark the boarder as back?`,
      pass.studentName,
      $localize`:@@hostel.outPass.return.message:The out-pass is closed with the time of return.`,
      $localize`:@@hostel.outPass.return.confirm:Mark back`,
      () => this.hostel.returnOutPass(undefined, pass.id),
    );
  }

  private confirm(title: string, item: string, message: string, confirmLabel: string, run: () => Observable<unknown>): void {
    const data: ConfirmDialogData = { kind: 'question', title, item, message, confirmLabel };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        run().subscribe({
          next: () => this.loadPasses(),
          error: (error: unknown) => this.toast.error(error),
        });
      }
    });
  }

  private dateTime(value: Date): string {
    return formatLocalDate(value, this.locale.culture, this.locale.userTimeZone, 'dateTime');
  }

  private loadStudents(campusId: string): void {
    this.students.getDirectory(undefined, campusId, undefined, undefined, undefined, undefined, undefined).subscribe({
      next: (students) =>
        this.studentOptions.set(students.map((student) => ({ id: student.id, name: `${student.firstName} ${student.lastName}` }))),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private loadPasses(): void {
    const campusId = this.campusId();
    if (campusId === null) {
      this.passes.set([]);
      return;
    }
    this.loading.set(true);
    this.hostel.getOutPasses(undefined, campusId, this.statusFilter() ?? undefined).subscribe({
      next: (passes) => {
        this.passes.set(passes);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.toast.error(error);
      },
    });
  }
}
