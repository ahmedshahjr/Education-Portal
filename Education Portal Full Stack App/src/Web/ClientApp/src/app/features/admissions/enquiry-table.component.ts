import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { saveDownload } from '../../shared/files/save-file';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, AdmissionEnquiryDto, AdmissionsClient, EnquiryStatus } from '../../web-api-client';
import { enquiryLevelLabel } from './enquiry-level-label';
import { isFinished } from './enquiry-status';

/** A row of the enquiries table. */
interface EnquiryRow {
  readonly id: string;
  readonly child: string;
  readonly parent: string;
  readonly phone: string;
  readonly channel: string;
  readonly status: string;
  readonly code: string;
  readonly nextFollowUpAt: Date | undefined;
  readonly enquiry: AdmissionEnquiryDto;
}

/** The enquiries of the campus, with the row actions and the button to record one. */
@Component({
  selector: 'app-enquiry-table',
  imports: [AppIconComponent, MatButtonModule, DataTableComponent, RouterLink, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-table.component.html',
  styleUrl: './admissions.css',
})
export class EnquiryTableComponent {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  readonly enquiries = input.required<readonly AdmissionEnquiryDto[]>();
  /** A campus is chosen and the user may record an enquiry on it. */
  readonly canRecord = input.required<boolean>();

  /** The user wants to close or reject this enquiry. */
  readonly closeRequested = output<AdmissionEnquiryDto>();

  protected readonly rows = computed<readonly EnquiryRow[]>(() =>
    this.enquiries().map((e) => ({
      id: e.id,
      child: e.childName,
      parent: e.parentName,
      phone: e.phone,
      channel: e.channel,
      status: e.status,
      code: e.code,
      nextFollowUpAt: e.nextFollowUpAt,
      enquiry: e,
    })),
  );

  /** The next follow-up date and the row's buttons, defined in the page's template (EDP-28, EDP-29). */
  private readonly parentCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('parentCell');
  private readonly nextCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('nextCell');
  private readonly actionsCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('actionsCell');
  private readonly document = inject(DOCUMENT);

  protected readonly columns = computed<DataTableColumn<EnquiryRow>[]>(() => [
    { key: 'code', header: $localize`:@@admissions.colCode:Enquiry code`, valueFn: (r) => r.code },
    { key: 'child', header: $localize`:@@admissions.colChild:Child`, valueFn: (r) => r.child },
    { key: 'level', filter: true, header: $localize`:@@admissions.colGrade:Grade`, valueFn: (r) => enquiryLevelLabel(r.enquiry.level) },
    { key: 'campus', filter: true, header: $localize`:@@admissions.colCampus:Campus`, valueFn: (r) => r.enquiry.campusName },
    { key: 'parent', header: $localize`:@@admissions.colParentPhone:Parent and phone`, valueFn: (r) => `${r.parent} ${r.phone}`, cell: this.parentCell() },
    { key: 'channel', filter: true, header: $localize`:@@admissions.colChannel:Channel`, valueFn: (r) => r.channel },
    { key: 'status', filter: true, header: $localize`:@@admissions.colStatus:Status`, valueFn: (r) => r.status },
    { key: 'officer', filter: true, header: $localize`:@@admissions.colOfficer:Officer`, valueFn: (r) => r.enquiry.assignedOfficerName ?? '' },
    { key: 'next', header: $localize`:@@admissions.colNextFollowUp:Next follow-up`, sortable: false, cell: this.nextCell() },
    { key: 'actions', header: $localize`:@@admissions.colActions:Actions`, sortable: false, cell: this.actionsCell() },
  ]);

  /** Only an enrolled child has an offer letter (the server answers not found for any other enquiry). */
  protected isEnrolled(row: EnquiryRow): boolean {
    return row.status === EnquiryStatus.Enrolled;
  }

  /** Approving needs the Approve right on the enquiry's campus and an enquiry that is still open. The server checks both again. */
  protected canEnrol(row: EnquiryRow): boolean {
    return !isFinished(row.enquiry.status) && this.rights.can(MODULE_CODES.admissions, AccessRight.Approve, row.enquiry.campusId);
  }

  /** Closing or rejecting changes the status, which needs the Edit right. */
  protected canClose(row: EnquiryRow): boolean {
    return !isFinished(row.enquiry.status) && this.rights.can(MODULE_CODES.admissions, AccessRight.Edit, row.enquiry.campusId);
  }

  protected enrolLabel(row: EnquiryRow): string {
    return $localize`:@@admissions.enrolLabel:Approve and enrol ${row.child}:name:`;
  }

  protected closeLabel(row: EnquiryRow): string {
    return $localize`:@@admissions.closeLabel:Close or reject the enquiry of ${row.child}:name:`;
  }

  /** Saves the offer letter of an enrolled child as a PDF. A failed request shows its message. */
  protected downloadOfferLetter(row: EnquiryRow): void {
    saveDownload(
      this.document,
      this.client.getOfferLetter(row.id),
      `offer-letter-${row.child.replace(/\s+/g, '-').toLowerCase()}.pdf`,
      (error) => this.toast.error(error),
    );
  }
}
