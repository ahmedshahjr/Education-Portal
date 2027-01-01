import { DecimalPipe } from '@angular/common';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { ChangeDetectionStrategy, Component, DOCUMENT, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { saveFile } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import { MyPayslipDto, TeacherPortalClient } from '../../web-api-client';

/**
 * The signed-in staff member's own payslips (EDP-63 self-service): one row per approved payroll run that paid them, with the
 * PDF to download. The server reads only the account's own line, so this page needs no right, only the HR & Payroll module.
 */
@Component({
  selector: 'app-my-payslips-page',
  imports: [MatTableModule, CalendarDatePipe, DecimalPipe, MatButtonModule, MatCardModule, EmptyStateComponent, LoadingStateComponent],
  templateUrl: './my-payslips.page.html',
  styleUrl: './my-payslips.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyPayslipsPage {
  private readonly portal = inject(TeacherPortalClient);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  /** The payslips, newest first, as the server returns them. Empty until the list loads. */
  readonly payslips = signal<readonly MyPayslipDto[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);
    this.portal.getMyPayslips().subscribe({
      next: (payslips) => {
        this.payslips.set(payslips);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessages(error)[0]);
        this.toast.error(error);
      },
    });
  }

  /** Downloads one payslip. The server answers 404 for a run that is not approved or is not this person's. */
  download(payslip: MyPayslipDto): void {
    this.portal.getMyPayslipPdf(payslip.runId).subscribe({
      next: (file) => saveFile(this.document, file.data, `payslip-${payslip.runId}.pdf`),
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
