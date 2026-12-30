import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { ToastService } from '../../shared/services/toast.service';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { BadgeTone, StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import {
  CreateInvoiceCommand,
  InvoiceDto,
  InvoicesClient,
  InvoiceStatus,
  SchoolSummaryDto,
} from '../../web-api-client';
import { InvoicePaymentDialog } from './invoice-payment.dialog';

/**
 * Master portal: one school's invoices, on their own tab. Each invoice shows its balance due, dates and, on
 * request, its totals, lines and payments. The master issues invoices, records a manual payment for the whole total and
 * voids an open invoice; the server checks each action (ADR-013).
 */
@Component({
  selector: 'app-school-invoices',
  imports: [DecimalPipe, LocalDatePipe, MatButtonModule, LoadingStateComponent, EmptyStateComponent, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-invoices.component.html',
  styleUrl: './school-invoices.component.css',
})
export class SchoolInvoicesComponent {
  private readonly invoicesClient = inject(InvoicesClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);

  readonly school = input.required<SchoolSummaryDto>();

  protected readonly invoices = signal<readonly InvoiceDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly expandedId = signal<string | null>(null);

  protected readonly invoiceStatuses = InvoiceStatus;

  constructor() {
    effect(() => {
      this.school();
      this.load();
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.invoices.set(null);
    this.invoicesClient.getInvoices(this.school().id).subscribe({
      next: (invoices) => this.invoices.set(invoices),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** What the school still owes: the total less the payments recorded so far, never below zero, to the cent. */
  protected balanceDue(invoice: InvoiceDto): number {
    const paid = invoice.payments.reduce((sum, payment) => sum + payment.amount, 0);
    return Math.max(0, Math.round((invoice.total - paid) * 100) / 100);
  }

  protected tone(status: InvoiceStatus): BadgeTone {
    switch (status) {
      case InvoiceStatus.Paid:
        return 'success';
      case InvoiceStatus.Open:
        return 'primary';
      default:
        return 'error';
    }
  }

  protected toggleDetails(invoice: InvoiceDto): void {
    this.expandedId.set(this.expandedId() === invoice.id ? null : invoice.id);
  }

  protected issue(nextPeriod: boolean): void {
    this.run(
      this.invoicesClient.createInvoice(new CreateInvoiceCommand({ schoolId: this.school().id, nextPeriod })),
      $localize`:@@invoices.issuedNotice:Invoice issued.`
    );
  }

  protected recordPayment(invoice: InvoiceDto): void {
    this.dialog
      .open<InvoicePaymentDialog, InvoiceDto, boolean>(InvoicePaymentDialog, { ...FORM_DIALOG, data: invoice })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  /** Asks first: a void invoice cannot be opened again. */
  protected confirmVoid(invoice: InvoiceDto): void {
    this.confirmation
      .ask({
        kind: 'warning',
        title: $localize`:@@invoices.voidTitle:Void this invoice?`,
        item: invoice.number,
        message: $localize`:@@invoices.voidMessage:It can no longer be paid or opened again. Its period can be invoiced again.`,
        confirmLabel: $localize`:@@invoices.voidConfirm:Void invoice`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.run(this.invoicesClient.voidInvoice(invoice.id), $localize`:@@invoices.voided:Invoice voided.`);
        }
      });
  }

  /** Runs one change, tells the master what happened and reloads, so the list always shows what the server holds. */
  private run(request: Observable<unknown>, done: string): void {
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
}
