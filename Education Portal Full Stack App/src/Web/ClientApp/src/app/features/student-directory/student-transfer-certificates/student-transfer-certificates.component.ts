import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { saveDownload } from '../../../shared/files/save-file';
import { ToastService } from '../../../shared/services/toast.service';
import { problemMessages } from '../../../core/http/problem-details';
import { CalendarDatePipe } from '../../../core/i18n/calendar-date.pipe';
import { fromApiDate } from '../../academic-calendar/academic-calendar.logic';
import { StudentLeavingClient, TransferCertificateItemDto } from '../../../web-api-client';

/**
 * The Transfer Certificates a student has been issued (EDP-30), with a button that prints each one as a PDF. The list comes from
 * the server, which checks the campus and the View right on every request.
 */
@Component({
  selector: 'app-student-transfer-certificates',
  imports: [MatButtonModule, CalendarDatePipe],
  templateUrl: './student-transfer-certificates.component.html',
  styleUrl: './student-transfer-certificates.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentTransferCertificatesComponent {
  /** The student's person public id. */
  readonly studentId = input.required<string>();

  private readonly client = inject(StudentLeavingClient);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  protected readonly certificates = signal<readonly TransferCertificateItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly empty = computed(() => this.certificates().length === 0);
  protected readonly day = fromApiDate;

  constructor() {
    // Reload when the student changes; the server still checks every request.
    effect(() => {
      const id = this.studentId();
      untracked(() => this.load(id));
    });
  }

  protected print(item: TransferCertificateItemDto): void {
    saveDownload(this.document, this.client.getTransferCertificatePdf(this.studentId(), item.number), `${item.number}.pdf`, (err) =>
      this.toast.error(err),
    );
  }

  private load(id: string): void {
    this.loadError.set(null);
    this.client.getTransferCertificates(id).subscribe({
      next: (list) => this.certificates.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }
}
