import { ChangeDetectionStrategy, Component, DOCUMENT, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { RightsService } from '../../core/rights/rights.service';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { saveFile } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ModuleCode, PayrollBankFileFormat, PayrollRunsClient, PayrollRunStatus, PayrollRunSummaryDto } from '../../web-api-client';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { billingMonthOf, isLockedRun } from './payroll-runs.logic';

/** What the signed-in user can do to one payroll run (EDP-59): recalculate, approve, disburse and download its files. Used by the list and the run's page. */
@Component({
  selector: 'app-payroll-run-actions',
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payroll-run-actions.component.html',
  styleUrl: './payroll-run-actions.component.css',
})
export class PayrollRunActionsComponent {
  private readonly runsClient = inject(PayrollRunsClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly confirmation = inject(ConfirmationService);
  private readonly locale = inject(LocaleService);

  readonly run = input.required<Pick<PayrollRunSummaryDto, 'id' | 'campusId' | 'status' | 'canApprove' | 'billingMonth'>>();
  /** The run was recalculated, approved or disbursed: whoever shows it must read it again. */
  readonly changed = output<void>();

  protected readonly busy = signal(false);

  /** A draft run can be calculated again after a salary, loan or leave changed (EDP-59). */
  protected canRecalculate(): boolean {
    return this.run().status === PayrollRunStatus.Draft && this.can(AccessRight.Create);
  }

  protected canApprove(): boolean {
    return this.run().canApprove && this.can(AccessRight.Approve);
  }

  /** The accountant marks an approved run as paid out (EDP-59). A disbursed run is never disbursed again. */
  protected canDisburse(): boolean {
    return this.run().status === PayrollRunStatus.Approved && this.can(AccessRight.Export);
  }

  protected canExportBankFile(): boolean {
    return isLockedRun(this.run()) && this.can(AccessRight.Export);
  }

  protected canDownloadPayslips(): boolean {
    return isLockedRun(this.run()) && this.can(AccessRight.View);
  }

  protected recalculate(): void {
    this.busy.set(true);
    this.runsClient.recalculate(this.run().id).subscribe({
      next: () => this.finished($localize`:@@payrollRuns.recalculated:The payroll run is recalculated. A second person must approve it.`),
      error: this.failed,
    });
  }

  /** An approved run is final, so the approval is asked about first. */
  protected approve(): void {
    this.confirmAndSend(
      $localize`:@@payrollRuns.approveTitle:Approve this payroll run?`,
      $localize`:@@payrollRuns.approveMessage:An approved run is final. Its pay can no longer be recalculated.`,
      $localize`:@@payrollRuns.approve:Approve run`,
      () => this.sendApproval(),
    );
  }

  private sendApproval(): void {
    this.busy.set(true);
    this.runsClient.approve(this.run().id).subscribe({
      next: () => this.finished($localize`:@@payrollRuns.approved:The payroll run is approved and is now final.`),
      error: this.failed,
    });
  }

  /** A disbursed run cannot go back to approved, so the step is asked about first. */
  protected disburse(): void {
    this.confirmAndSend(
      $localize`:@@payrollRuns.disburseTitle:Mark this payroll run as disbursed?`,
      $localize`:@@payrollRuns.disburseMessage:Do this only once the salaries are paid out. It cannot be undone.`,
      $localize`:@@payrollRuns.disburse:Mark as disbursed`,
      () => this.sendDisbursement(),
    );
  }

  private sendDisbursement(): void {
    this.busy.set(true);
    this.runsClient.disburse(this.run().id).subscribe({
      next: () => this.finished($localize`:@@payrollRuns.disbursed:The payroll run is marked as disbursed.`),
      error: this.failed,
    });
  }

  protected downloadBankFile(): void {
    this.busy.set(true);
    this.runsClient.getBankFile(this.run().id, PayrollBankFileFormat.GlobalDefault).subscribe({
      next: (file) => this.save(file.data, 'payroll-bank', 'csv'),
      error: this.failed,
    });
  }

  /** All payslips of the run as one ZIP (EDP-59). */
  protected downloadAllPayslips(): void {
    this.busy.set(true);
    this.runsClient.getPayslips(this.run().id).subscribe({
      next: (file) => this.save(file.data, 'payslips', 'zip'),
      error: this.failed,
    });
  }

  /** Asks about a step on this run, named by its billing month, and sends it once confirmed. */
  private confirmAndSend(title: string, message: string, confirmLabel: string, send: () => void): void {
    const item = formatCalendarDate(billingMonthOf(this.run()), this.locale.culture, 'monthYear');
    this.confirmation.ask({ kind: 'question', title, item, message, confirmLabel }).subscribe((confirmed) => {
      if (confirmed) {
        send();
      }
    });
  }

  private can(right: AccessRight): boolean {
    return this.rights.can(ModuleCode.HrPayroll, right, this.run().campusId);
  }

  private save(data: Blob, name: string, extension: string): void {
    this.busy.set(false);
    saveFile(this.document, data, `${name}-${dateKey(billingMonthOf(this.run())).slice(0, 7)}.${extension}`);
  }

  private finished(message: string): void {
    this.busy.set(false);
    this.toast.success(message);
    this.changed.emit();
  }

  private readonly failed = (error: unknown): void => {
    this.busy.set(false);
    this.toast.error(error);
  };
}
