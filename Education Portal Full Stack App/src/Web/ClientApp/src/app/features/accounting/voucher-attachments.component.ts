import { ChangeDetectionStrategy, Component, inject, input, OnChanges, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, API_BASE_URL, JournalVouchersClient, VoucherAttachmentDto } from '../../web-api-client';
import { attachmentProblem, MAX_ATTACHMENTS } from './voucher-attachments.logic';

/** The support documents of one voucher: a list with downloads, and a file picker for users who may add one (EDP-90). */
@Component({
  selector: 'app-voucher-attachments',
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './voucher-attachments.component.html',
  styleUrl: './voucher-attachments.component.css',
})
export class VoucherAttachmentsComponent implements OnChanges {
  private readonly vouchers = inject(JournalVouchersClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly apiBase = inject(API_BASE_URL);

  readonly voucherId = input.required<string>();
  readonly campusId = input.required<string>();

  protected readonly files = signal<readonly VoucherAttachmentDto[]>([]);
  protected readonly problem = signal<string | null>(null);
  protected readonly uploading = signal(false);
  protected readonly maxFiles = MAX_ATTACHMENTS;

  ngOnChanges(): void {
    this.files.set([]);
    this.problem.set(null);
    this.load();
  }

  protected canAdd(): boolean {
    return this.rights.can(MODULE_CODES.accounting, AccessRight.Create, this.campusId());
  }

  /** The server checks the right again on every download. */
  protected url(file: VoucherAttachmentDto): string {
    return `${this.apiBase}/api/JournalVouchers/${this.voucherId()}/attachments/${file.id}`;
  }

  protected choose(event: Event): void {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    picker.value = '';
    if (!file) {
      return;
    }

    this.problem.set(attachmentProblem(file, this.files().length));
    if (this.problem() === null) {
      this.upload(file);
    }
  }

  private upload(file: File): void {
    this.uploading.set(true);
    this.vouchers.uploadAttachment(undefined, this.voucherId(), { data: file, fileName: file.name }).subscribe({
      next: () => {
        this.uploading.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.uploading.set(false);
        this.toast.error(error);
      },
    });
  }

  private load(): void {
    const voucherId = this.voucherId();
    this.vouchers.getAttachments(undefined, voucherId).subscribe({
      // A late answer for a voucher that is no longer open is ignored.
      next: (files) => {
        if (voucherId === this.voucherId()) {
          this.files.set(files);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
