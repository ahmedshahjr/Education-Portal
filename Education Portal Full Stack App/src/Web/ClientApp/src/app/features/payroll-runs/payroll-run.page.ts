import { DecimalPipe, DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { saveFile } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ModuleCode,
  PayrollLineDto,
  PayrollRunDetailDto,
  PayrollRunsClient,
  PayrollRunStatus,
} from '../../web-api-client';
import { PayrollRunActionsComponent } from './payroll-run-actions.component';
import { billingMonthOf, isLockedRun, payrollStatusLabel } from './payroll-runs.logic';

/**
 * One payroll run on its own page (EDP-59, EDP-124): each staff member's pay, the ledger posting, and each payslip once the
 * run is approved. The server decides whether the user may see it: another school's or campus's run is refused.
 */
@Component({
  selector: 'app-payroll-run-page',
  imports: [
    RouterLink,
    DecimalPipe,
    MatButtonModule,
    MatCardModule,
    MatTableModule,
    MatTabsModule,
    CalendarDatePipe,
    PageHeaderComponent,
    LoadingStateComponent,
    PayrollRunActionsComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payroll-run.page.html',
  styleUrl: './payroll-runs.page.css',
})
export class PayrollRunPage {
  private readonly runsClient = inject(PayrollRunsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  protected readonly pageTitle = $localize`:@@payrollRuns.runTitle:Payroll run`;

  /** The run's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly run = signal<PayrollRunDetailDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  private readonly campuses = signal<readonly CampusDto[]>([]);

  protected readonly draft = PayrollRunStatus.Draft;
  protected readonly disbursed = PayrollRunStatus.Disbursed;
  protected readonly statusLabel = payrollStatusLabel;
  protected readonly monthOf = billingMonthOf;

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => {
        this.run.set(null);
        this.load(id);
      });
    });
    // The campus name is only a label: the run is shown even when the campuses cannot be read.
    this.campusesClient.getCampuses().subscribe({ next: (campuses) => this.campuses.set(campuses), error: () => undefined });
  }

  protected campusName(campusId: string): string {
    return this.campuses().find((campus) => campus.id === campusId)?.name ?? '';
  }

  protected canViewPayslips(run: PayrollRunDetailDto): boolean {
    return isLockedRun(run) && this.rights.can(ModuleCode.HrPayroll, AccessRight.View, run.campusId);
  }

  protected load(id: string): void {
    this.loadError.set(null);
    this.runsClient.getRun(id).subscribe({
      next: (run) => this.run.set(run),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected downloadPayslip(run: PayrollRunDetailDto, line: PayrollLineDto): void {
    this.busy.set(true);
    this.runsClient.getPayslip(run.id, line.staffId).subscribe({
      next: (file) => {
        this.busy.set(false);
        saveFile(this.document, file.data, `payslip-${line.staffName.replace(/\s+/g, '-').toLowerCase()}.pdf`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }
}
