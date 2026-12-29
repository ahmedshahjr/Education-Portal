import { computed, inject, Injectable, signal } from '@angular/core';
import { problemMessages } from '../../core/http/problem-details';
import { FeeInvoiceDto, FeeInvoiceStatus, FeeReceiptDto, MyChildFeeInvoiceDto, ParentsClient } from '../../web-api-client';
import { ChildRecords } from './child-records';
import { ChildSelection } from './child-selection';

/** What the parent has chosen on the Fees tab, kept while they look at other tabs (EDP-66). */
@Injectable()
export class ChildFeesState {
  private readonly parents = inject(ParentsClient);
  private readonly selection = inject(ChildSelection);
  readonly records = inject(ChildRecords);

  /** Client-side filters over the loaded invoices (EDP-66). They only narrow what the server returned; the server stays the authority. */
  readonly academicYearFilter = signal('');
  readonly statusFilter = signal<'all' | 'open' | 'paid'>('all');
  readonly academicYears = computed(() =>
    [...new Set((this.records.fees()?.invoices ?? []).map((invoice) => invoice.academicYear))].sort((a, b) => a.localeCompare(b)),
  );
  readonly filteredInvoices = computed(() => {
    const invoices = this.records.fees()?.invoices ?? [];
    const year = this.academicYearFilter();
    const status = this.statusFilter();
    return invoices.filter((invoice) => {
      if (year && invoice.academicYear !== year) {
        return false;
      }
      if (status === 'open') {
        return invoice.status !== FeeInvoiceStatus.Paid;
      }
      if (status === 'paid') {
        return invoice.status === FeeInvoiceStatus.Paid;
      }
      return true;
    });
  });
  /** The invoice opened in the detail panel: its lines and payments, read only (EDP-66). */
  readonly selectedInvoice = signal<MyChildFeeInvoiceDto | null>(null);
  readonly invoiceError = signal<string | null>(null);
  readonly pdfError = signal<string | null>(null);
  /** The receipt opened in the read-only detail panel (EDP-66). */
  readonly selectedReceipt = signal<FeeReceiptDto | null>(null);
  readonly receiptError = signal<string | null>(null);
  readonly receiptPdfError = signal<string | null>(null);
  /** Forgets the previous child's choices. */
  reset(): void {
    this.academicYearFilter.set('');
    this.statusFilter.set('all');
    this.selectedInvoice.set(null);
    this.invoiceError.set(null);
    this.pdfError.set(null);
    this.selectedReceipt.set(null);
    this.receiptError.set(null);
    this.receiptPdfError.set(null);
  }

  /** Opens one invoice's lines and payments for the selected child. A late reply for another child is ignored. */
  openInvoice(invoice: FeeInvoiceDto): void {
    const childId = this.selection.selectedId()!;
    this.invoiceError.set(null);
    this.selectedInvoice.set(null);
    this.parents.getMyChildFeeInvoice(childId, invoice.id).subscribe({
      next: (detail) => this.records.ifSelected(childId, () => this.selectedInvoice.set(detail)),
      error: (error: unknown) => this.records.ifSelected(childId, () => this.invoiceError.set(problemMessages(error)[0])),
    });
  }

  closeInvoice(): void {
    this.selectedInvoice.set(null);
    this.invoiceError.set(null);
  }

  /** Downloads one of the selected child's invoices. The server refuses an invoice of a child whose fees are not linked to the parent. */
  downloadInvoice(invoice: FeeInvoiceDto): void {
    this.pdfError.set(null);
    this.parents.getMyChildFeeInvoicePdf(invoice.id).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${invoice.number}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.pdfError.set(problemMessages(error)[0]),
    });
  }

  downloadReceipt(receipt: FeeReceiptDto): void {
    this.receiptPdfError.set(null);
    this.parents.getMyChildFeeReceiptPdf(receipt.id).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${receipt.number}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.receiptPdfError.set(problemMessages(error)[0]),
    });
  }

  /** Opens one receipt for the selected child, read only. A late reply for another child is ignored. */
  openReceipt(receipt: FeeReceiptDto): void {
    const childId = this.selection.selectedId()!;
    this.receiptError.set(null);
    this.selectedReceipt.set(null);
    this.parents.getMyChildFeeReceipt(childId, receipt.id).subscribe({
      next: (detail) => this.records.ifSelected(childId, () => this.selectedReceipt.set(detail)),
      error: (error: unknown) => this.records.ifSelected(childId, () => this.receiptError.set(problemMessages(error)[0])),
    });
  }

  closeReceipt(): void {
    this.selectedReceipt.set(null);
    this.receiptError.set(null);
  }
}
