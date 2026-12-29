import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { CampusFilterComponent } from '../../shared/components/campus-filter/campus-filter.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ClearExitDepartmentCommand,
  DepartmentClearanceDto,
  ExitClearanceDto,
  ExitClearanceStatus,
  ExitClearancesClient,
  ExitDepartment,
  ExitType,
  ModuleCode,
  StartExitClearanceCommand,
  UserDetailsClient,
  UserDetailsDto,
} from '../../web-api-client';
import { exitDepartmentLabel, exitStatusLabel, exitTypeLabel, isStaffMember, filterExits, departmentOf } from './exit-clearances.logic';

/**
 * HR & Payroll: staff who are leaving. An exit is opened with a reason and exit date, each department (Library, Inventory,
 * Loans) signs it off, and the principal completes it once all three have cleared. The server checks the module, the rights
 * and the campus on every request; this screen only hides what the user may not do.
 */
@Component({
  selector: 'app-exit-clearances-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    CalendarDatePipe,
    LocalDatePipe,
    CampusFilterComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PageHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exit-clearances.page.html',
  styleUrl: './exit-clearances.page.css',
})
export class ExitClearancesPage {
  private readonly exitsClient = inject(ExitClearancesClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly document = inject(DOCUMENT);

  protected readonly exits = signal<readonly ExitClearanceDto[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly staff = signal<readonly UserDetailsDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  /** The campus the list is filtered to, or null for all campuses. */
  protected readonly selectedCampusId = signal<string | null>(null);
  /** The status the list is filtered to, or null for all statuses. */
  protected readonly selectedStatus = signal<ExitClearanceStatus | null>(null);
  /** The first and last exit date the list is filtered to, or null for no bound. */
  protected readonly fromDate = signal<Date | null>(null);
  protected readonly toDate = signal<Date | null>(null);

  protected readonly types = [ExitType.Resignation, ExitType.Termination];
  protected readonly departments = [ExitDepartment.Library, ExitDepartment.Inventory, ExitDepartment.Loans];
  protected readonly statuses = [ExitClearanceStatus.InProgress, ExitClearanceStatus.Cleared, ExitClearanceStatus.Completed];

  protected readonly campusOptions = computed(() => this.campuses().map((campus) => ({ id: campus.id, name: campus.name })));
  protected readonly staffOptions = computed(() => this.staff().filter(isStaffMember));
  protected readonly visibleExits = computed(() =>
    filterExits(this.exits() ?? [], {
      campusId: this.selectedCampusId(),
      status: this.selectedStatus(),
      from: this.fromDate(),
      to: this.toDate(),
    }),
  );

  protected readonly startForm = this.formBuilder.nonNullable.group({
    campusId: ['', Validators.required],
    staffId: ['', Validators.required],
    type: [ExitType.Resignation, Validators.required],
    exitDate: [null as Date | null, Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(500), Validators.pattern(/\S/)]],
  });

  constructor() {
    // The staff directory's "Initiate exit" action names the person and their campus in the URL.
    const params = inject(ActivatedRoute, { optional: true })?.snapshot.queryParamMap;
    this.startForm.patchValue({ campusId: params?.get('campusId') ?? '', staffId: params?.get('staffId') ?? '' });
    this.loadCampuses();
    this.loadStaff();
    this.load();
  }

  protected canStart(): boolean {
    return this.rights.can(ModuleCode.HrPayroll, AccessRight.Create);
  }

  protected canSignOff(exit: ExitClearanceDto, department: ExitDepartment): boolean {
    return exit.status !== ExitClearanceStatus.Completed && !departmentOf(exit, department).cleared && this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve, exit.campusId);
  }

  /** The principal's final sign-off is offered on every open exit, and enabled only once all three departments have cleared. */
  protected canComplete(exit: ExitClearanceDto): boolean {
    return exit.status !== ExitClearanceStatus.Completed && this.rights.can(ModuleCode.HrPayroll, AccessRight.Approve, exit.campusId);
  }

  protected isCleared(exit: ExitClearanceDto): boolean {
    return exit.status === ExitClearanceStatus.Cleared;
  }

  protected canDownloadCertificate(exit: ExitClearanceDto): boolean {
    return exit.status !== ExitClearanceStatus.InProgress && this.rights.can(ModuleCode.HrPayroll, AccessRight.View, exit.campusId);
  }

  protected downloadCertificate(exit: ExitClearanceDto): void {
    this.busy.set(true);
    this.exitsClient.getNoDuesCertificate(exit.id).subscribe({
      next: (file) => {
        this.busy.set(false);
        this.saveFile(file.data, `no-dues-certificate-${exit.staffName.replace(/\s+/g, '-').toLowerCase()}.pdf`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected canRecheck(exit: ExitClearanceDto): boolean {
    return exit.status === ExitClearanceStatus.InProgress && this.rights.can(ModuleCode.HrPayroll, AccessRight.Create, exit.campusId);
  }

  protected clearanceOf(exit: ExitClearanceDto, department: ExitDepartment): DepartmentClearanceDto {
    return departmentOf(exit, department);
  }

  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected typeLabel(type: ExitType): string {
    return exitTypeLabel(type);
  }

  protected statusLabel(status: ExitClearanceStatus): string {
    return exitStatusLabel(status);
  }

  protected departmentLabel(department: ExitDepartment): string {
    return exitDepartmentLabel(department);
  }

  protected load(): void {
    this.loadError.set(null);
    this.exitsClient.getExits(undefined, undefined).subscribe({
      next: (exits) => this.exits.set(exits),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected signOff(exit: ExitClearanceDto, department: ExitDepartment): void {
    this.run(
      this.exitsClient.clearDepartment(exit.id, new ClearExitDepartmentCommand({ exitId: exit.id, department })),
      $localize`:@@exitClearances.signedOff:Department signed off.`,
    );
  }

  protected recheck(exit: ExitClearanceDto): void {
    this.run(this.exitsClient.recheck(exit.id), $localize`:@@exitClearances.rechecked:The automatic departments were checked.`);
  }

  protected complete(exit: ExitClearanceDto): void {
    this.run(this.exitsClient.complete(exit.id), $localize`:@@exitClearances.completed:The exit is complete.`);
  }

  protected start(): void {
    if (this.startForm.invalid || this.busy()) {
      this.startForm.markAllAsTouched();
      return;
    }
    const value = this.startForm.getRawValue();
    this.busy.set(true);
    this.exitsClient
      .start(
        new StartExitClearanceCommand({
          campusId: value.campusId,
          staffId: value.staffId,
          type: value.type,
          exitDate: value.exitDate ?? undefined,
          reason: value.reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.startForm.reset({ campusId: value.campusId, staffId: '', type: ExitType.Resignation, exitDate: null, reason: '' });
          this.toast.success($localize`:@@exitClearances.started:The exit clearance is open.`);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  private saveFile(data: Blob, fileName: string): void {
    const url = URL.createObjectURL(data);
    const link = this.document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  private run(request: Observable<void>, done: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  private loadCampuses(): void {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: () => this.campuses.set([]),
    });
  }

  private loadStaff(): void {
    this.peopleClient.getUserDetails(undefined).subscribe({
      next: (people) => this.staff.set(people),
      error: () => this.staff.set([]),
    });
  }
}
