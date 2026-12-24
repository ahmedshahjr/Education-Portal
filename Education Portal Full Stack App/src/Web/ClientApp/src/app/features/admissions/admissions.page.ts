import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { saveDownload } from '../../shared/files/save-file';
import { phoneValidator, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import { ToastService } from '../../shared/services/toast.service';
import {
  AdmissionEnquiryDto,
  AdmissionsClient,
  ApproveAndEnrolEnquiryCommand,
  ChangeEnquiryStatusCommand,
  ClassOfferingDto,
  ClassWaitlistEntryDto,
  ClassOfferingsClient,
  CreateAdmissionEnquiryCommand,
  EnquiryChannel,
  EnquiryStatus,
  JoinClassWaitlistCommand,
} from '../../web-api-client';

/** The limits the server checks (AdmissionEnquiry), repeated here so the form says what is wrong before it is sent. */
export const ENQUIRY_NAME_MAX_LENGTH = 100;
export const ENQUIRY_MESSAGE_MAX_LENGTH = 1000;

/** The limit of the reason given when an enquiry is closed (AdmissionEnquiry.ClosingReasonMaxLength). */
export const ENQUIRY_CLOSING_REASON_MAX_LENGTH = 500;

/** The name limit of a student's person record (UserDetails), repeated here for the enrol form. */
export const STUDENT_NAME_MAX_LENGTH = 100;

/** A row of the enquiries table. */
interface EnquiryRow {
  readonly id: string;
  readonly child: string;
  readonly parent: string;
  readonly phone: string;
  readonly channel: string;
  readonly status: string;
}

/**
 * The admission enquiries of the selected campus (Admissions module, T-006.1). Staff record an enquiry taken by phone or in
 * person and see the ones already on the campus. Only the server decides rights; this page hides what the user cannot do.
 */
@Component({
  selector: 'app-admissions-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admissions.page.html',
  styleUrl: './admissions.css',
})
export class AdmissionsPage implements OnInit {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly childMax = ENQUIRY_NAME_MAX_LENGTH;
  protected readonly phoneMax = PHONE_MAX_LENGTH;
  protected readonly messageMax = ENQUIRY_MESSAGE_MAX_LENGTH;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    channel: [EnquiryChannel.Phone as EnquiryChannel, Validators.required],
    childName: ['', [Validators.required, Validators.maxLength(ENQUIRY_NAME_MAX_LENGTH)]],
    parentName: ['', [Validators.required, Validators.maxLength(ENQUIRY_NAME_MAX_LENGTH)]],
    phone: ['', [Validators.required, phoneValidator]],
    message: ['', [Validators.maxLength(ENQUIRY_MESSAGE_MAX_LENGTH)]],
  });

  protected readonly nameMax = STUDENT_NAME_MAX_LENGTH;

  protected readonly enrolForm = inject(FormBuilder).nonNullable.group({
    enquiryId: ['', Validators.required],
    classOfferingId: ['', Validators.required],
    waitlistClassId: [''],
    firstName: ['', [Validators.required, Validators.maxLength(STUDENT_NAME_MAX_LENGTH)]],
    middleName: ['', [Validators.maxLength(STUDENT_NAME_MAX_LENGTH)]],
    lastName: ['', [Validators.required, Validators.maxLength(STUDENT_NAME_MAX_LENGTH)]],
  });

  protected readonly enquiries = signal<readonly AdmissionEnquiryDto[]>([]);
  /** Enquiries that can still be approved: not yet enrolled and not closed. */
  protected readonly openEnquiries = computed(() =>
    this.enquiries().filter((e) => e.status !== EnquiryStatus.Enrolled && e.status !== EnquiryStatus.Closed),
  );
  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  /** Full classes on the enquiry's campus, which a child can join the waitlist of (EDP-29). */
  protected readonly fullOfferings = signal<readonly ClassOfferingDto[]>([]);
  /** The children waiting for the chosen full class, in line order. */
  protected readonly waitlist = signal<readonly ClassWaitlistEntryDto[]>([]);
  protected readonly rejectMax = ENQUIRY_CLOSING_REASON_MAX_LENGTH;

  protected readonly rejectForm = inject(FormBuilder).nonNullable.group({
    enquiryId: ['', Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(ENQUIRY_CLOSING_REASON_MAX_LENGTH)]],
  });

  protected readonly rejecting = signal(false);
  protected readonly rejectBusy = signal(false);
  protected readonly rejectErrors = signal<readonly string[]>([]);
  protected readonly enrolling = signal(false);
  /** The errors of the open panel, whichever it is. */
  protected readonly panelErrors = computed(() => (this.rejecting() ? this.rejectErrors() : this.enrolErrors()));
  protected readonly enrolBusy = signal(false);
  protected readonly enrolErrors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);
  protected readonly adding = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly EnquiryRow[]>(() =>
    this.enquiries().map((e) => ({
      id: e.id,
      child: e.childName,
      parent: e.parentName,
      phone: e.phone,
      channel: e.channel,
      status: e.status,
    })),
  );

  /** The button template of the offer letter column, defined in the page's template (EDP-29). */
  private readonly offerCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('offerCell');
  private readonly document = inject(DOCUMENT);

  protected readonly columns = computed<DataTableColumn<EnquiryRow>[]>(() => [
    { key: 'child', header: $localize`:@@admissions.colChild:Child`, valueFn: (r) => r.child },
    { key: 'parent', header: $localize`:@@admissions.colParent:Parent`, valueFn: (r) => r.parent },
    { key: 'phone', header: $localize`:@@admissions.colPhone:Phone`, valueFn: (r) => r.phone },
    { key: 'status', header: $localize`:@@admissions.colStatus:Status`, valueFn: (r) => r.status },
    { key: 'offer', header: $localize`:@@admissions.colOffer:Offer letter`, sortable: false, cell: this.offerCell() },
  ]);

  /** Only an enrolled child has an offer letter (the server answers not found for any other enquiry). */
  protected isEnrolled(row: EnquiryRow): boolean {
    return row.status === EnquiryStatus.Enrolled;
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

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    // No filter yet: the list shows every enquiry the school can see (the filter screen is a separate ticket).
    this.client.getEnquiries(undefined, undefined, undefined, undefined, undefined, undefined, undefined).subscribe({
      next: (list) => this.enquiries.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.form.reset({ channel: EnquiryChannel.Phone, childName: '', parentName: '', phone: '', message: '' });
    this.adding.set(true);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const campusId = this.campusScope.selectedId();
    if (!campusId) {
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .createEnquiry(
        new CreateAdmissionEnquiryCommand({
          campusId,
          channel: value.channel,
          childName: value.childName.trim(),
          parentName: value.parentName.trim(),
          phone: value.phone.trim(),
          message: value.message.trim() || undefined,
        }),
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.adding.set(false);
          this.toast.success($localize`:@@admissions.saved:Enquiry recorded.`);
          this.load();
        },
        error: (err) => {
          this.busy.set(false);
          this.errors.set(problemMessages(err));
        },
      });
  }

  protected startEnrol(): void {
    this.errors.set([]);
    this.waitlist.set([]);
    this.enrolErrors.set([]);
    this.offerings.set([]);
    this.enrolForm.reset({ enquiryId: '', classOfferingId: '', firstName: '', middleName: '', lastName: '' });
    this.adding.set(false);
    this.enrolling.set(true);
  }

  /** Fills the names from the child's name and lists the campus's classes that still have a seat. */
  protected pickEnquiry(enquiryId: string): void {
    const enquiry = this.openEnquiries().find((e) => e.id === enquiryId);
    if (!enquiry) {
      return;
    }

    const [first = '', ...rest] = enquiry.childName.trim().split(/\s+/);
    this.enrolForm.patchValue({ enquiryId, classOfferingId: '', firstName: first, middleName: '', lastName: rest.join(' ') });
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (list) => {
        const campusClasses = list.filter((o) => o.campusId === enquiry.campusId);
        this.offerings.set(campusClasses.filter((o) => o.seatsAvailable > 0));
        this.fullOfferings.set(campusClasses.filter((o) => o.seatsAvailable === 0));
      },
      error: (err) => this.enrolErrors.set(problemMessages(err)),
    });
  }

  protected enrol(): void {
    if (this.enrolForm.invalid) {
      this.enrolForm.markAllAsTouched();
      return;
    }

    const value = this.enrolForm.getRawValue();
    this.enrolBusy.set(true);
    this.enrolErrors.set([]);
    this.client
      .approveAndEnrol(
        value.enquiryId,
        new ApproveAndEnrolEnquiryCommand({
          enquiryId: value.enquiryId,
          classOfferingId: value.classOfferingId,
          firstName: value.firstName.trim(),
          middleName: value.middleName.trim() || undefined,
          lastName: value.lastName.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.enrolBusy.set(false);
          this.enrolling.set(false);
          this.toast.success($localize`:@@admissions.enrolled:Student enrolled.`);
          this.load();
        },
        error: (err) => {
          this.enrolBusy.set(false);
          this.enrolErrors.set(problemMessages(err));
        },
      });
  }

  /** Loads the waitlist of the full class the staff member picked, so they can see who is ahead. */
  protected pickWaitlistClass(classOfferingId: string): void {
    this.waitlist.set([]);
    if (!classOfferingId) {
      return;
    }

    this.client.listWaitlist(classOfferingId).subscribe({
      next: (entries) => this.waitlist.set(entries),
      error: (err) => this.enrolErrors.set(problemMessages(err)),
    });
  }

  /** Puts the child on the waitlist of a full class. The server refuses a class with a free seat. */
  protected joinWaitlist(): void {
    const value = this.enrolForm.getRawValue();
    if (!value.enquiryId || !value.waitlistClassId) {
      return;
    }

    this.enrolBusy.set(true);
    this.enrolErrors.set([]);
    this.client
      .joinWaitlist(
        value.enquiryId,
        new JoinClassWaitlistCommand({ enquiryId: value.enquiryId, classOfferingId: value.waitlistClassId }),
      )
      .subscribe({
        next: () => {
          this.enrolBusy.set(false);
          this.enrolling.set(false);
          this.toast.success($localize`:@@admissions.waitlisted:Child added to the waitlist.`);
          this.load();
        },
        error: (err) => {
          this.enrolBusy.set(false);
          this.enrolErrors.set(problemMessages(err));
        },
      });
  }

  protected startReject(): void {
    this.errors.set([]);
    this.rejectErrors.set([]);
    this.rejectForm.reset({ enquiryId: '', reason: '' });
    this.adding.set(false);
    this.enrolling.set(false);
    this.rejecting.set(true);
  }

  /** Closes the enquiry with the reason the school gave. The server requires the reason, and so does this form. */
  protected reject(): void {
    const value = this.rejectForm.getRawValue();
    if (this.rejectForm.invalid || !value.reason.trim()) {
      this.rejectForm.markAllAsTouched();
      return;
    }

    this.rejectBusy.set(true);
    this.rejectErrors.set([]);
    this.client
      .changeEnquiryStatus(
        value.enquiryId,
        new ChangeEnquiryStatusCommand({
          enquiryId: value.enquiryId,
          status: EnquiryStatus.Closed,
          closingReason: value.reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.rejectBusy.set(false);
          this.rejecting.set(false);
          this.toast.success($localize`:@@admissions.rejected:Enquiry closed.`);
          this.load();
        },
        error: (err) => {
          this.rejectBusy.set(false);
          this.rejectErrors.set(problemMessages(err));
        },
      });
  }

  /** Closes whichever of the two panels (approve and enrol, or close an enquiry) is open. */
  protected cancelPanel(): void {
    this.enrolling.set(false);
    this.rejecting.set(false);
    this.enrolErrors.set([]);
    this.rejectErrors.set([]);
  }

  protected cancel(): void {
    this.adding.set(false);
    this.errors.set([]);
  }
}
