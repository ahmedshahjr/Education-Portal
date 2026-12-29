import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { problemMessages } from '../../../core/http/problem-details';
import { LocalDatePipe } from '../../../core/i18n/local-date.pipe';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { ToastService } from '../../../shared/services/toast.service';
import { AccessRight, EnquiryDocumentsClient, EnquiryDocumentStatusDto, RecordEnquiryDocumentCommand } from '../../../web-api-client';

/** The school's document checklist for one enquiry, with what has arrived and a button to mark the rest received (EDP-29). */
@Component({
  selector: 'app-enquiry-documents',
  imports: [MatButtonModule, LocalDatePipe],
  templateUrl: './enquiry-documents.component.html',
  styleUrl: '../enquiry-detail/enquiry-detail.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EnquiryDocumentsComponent implements OnInit {
  readonly enquiryId = input.required<string>();
  /** True for a closed or rejected enquiry, which takes no more documents. */
  readonly closed = input(false);

  private readonly client = inject(EnquiryDocumentsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  protected readonly documents = signal<readonly EnquiryDocumentStatusDto[] | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);
  /** Marking a document received needs the Edit right; the server checks it again. */
  protected readonly canRecord = computed(() => !this.closed() && this.rights.can(MODULE_CODES.admissions, AccessRight.Edit));

  ngOnInit(): void {
    this.load();
  }

  protected markReceived(document: EnquiryDocumentStatusDto): void {
    const enquiryId = this.enquiryId();
    this.busy.set(true);
    this.errors.set([]);
    this.client.record(enquiryId, new RecordEnquiryDocumentCommand({ enquiryId, documentId: document.documentId })).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@enquiryDocuments.saved:Document marked as received.`);
        this.load();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }

  private load(): void {
    this.client.getDocuments(this.enquiryId()).subscribe({
      next: (list) => this.documents.set(list),
      error: (problem: unknown) => this.errors.set(problemMessages(problem)),
    });
  }
}
