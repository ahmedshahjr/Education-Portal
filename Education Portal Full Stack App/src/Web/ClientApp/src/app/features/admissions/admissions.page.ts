import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { AbstractControl, FormBuilder, FormControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { EnquiryDetailComponent } from './enquiry-detail/enquiry-detail.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { saveDownload } from '../../shared/files/save-file';
import { phoneValidator, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import {
  ADDRESS_MAX_LENGTH,
  CITY_MAX_LENGTH,
  FATHER_NAME_MAX_LENGTH,
  genderLabel,
  NATIONALITY_MAX_LENGTH,
  PREVIOUS_SCHOOL_MAX_LENGTH,
} from '../academics/student-admission.page';
import { ToastService } from '../../shared/services/toast.service';
import {
  AdmissionEnquiryDto,
  AdmissionsClient,
  EnquiryOfficerDto,
  EnrolmentPreviewDto,
  ClassLevel,
  Gender,
  ApproveAndEnrolEnquiryCommand,
  ChangeEnquiryStatusCommand,
  ClassOfferingDto,
  ClassWaitlistEntryDto,
  ClassOfferingsClient,
  CreateAdmissionEnquiryCommand,
  EnquiryChannel,
  EnquiryDocumentsClient,
  EnquiryDocumentStatusDto,
  ProvisionalEnrolmentDto,
  ProvisionalEnrolmentsClient,
  EnquiryStatus,
  JoinClassWaitlistCommand,
} from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';
import { childAgeValidator } from './enquiry-age';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';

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
  readonly code: string;
  readonly nextFollowUpAt: Date | undefined;
  readonly enquiry: AdmissionEnquiryDto;
}

/**
 * The admission enquiries of the selected campus (Admissions module, T-006.1). Staff record an enquiry taken by phone or in
 * person and see the ones already on the campus. Only the server decides rights; this page hides what the user cannot do.
 */
/** A yyyy-MM-dd value as a local date, which the generated client writes back as the same calendar day. */
const localDate = (key: string): Date => {
  const [year = 0, month = 1, day = 1] = key.split('-').map(Number);
  return new Date(year, month - 1, day);
};

@Component({
  selector: 'app-admissions-page',
  providers: [provideNativeDateAdapter()],
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, DataTableComponent, PageHeaderComponent, EnquiryDetailComponent, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admissions.page.html',
  styleUrl: './admissions.css',
})
export class AdmissionsPage implements OnInit {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly documentsClient = inject(EnquiryDocumentsClient);
  private readonly provisionalClient = inject(ProvisionalEnrolmentsClient);
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly childMax = ENQUIRY_NAME_MAX_LENGTH;
  protected readonly phoneMax = PHONE_MAX_LENGTH;
  protected readonly messageMax = ENQUIRY_MESSAGE_MAX_LENGTH;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    channel: [EnquiryChannel.Phone as EnquiryChannel, Validators.required],
    childName: ['', [Validators.required, Validators.maxLength(ENQUIRY_NAME_MAX_LENGTH)]],
    /** As yyyy-MM-dd. The server refuses a child younger than 3 or older than 30, so the form says so first. */
    dateOfBirth: ['', [Validators.required, childAgeValidator]],
    level: ['' as ClassLevel | '', Validators.required],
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
    /** The admission form (EDP-29): the student profile is created with the enrolment. */
    gender: ['', Validators.required],
    dateOfBirth: ['', Validators.required],
    fatherName: ['', [Validators.required, Validators.maxLength(FATHER_NAME_MAX_LENGTH)]],
    nationality: ['', [Validators.required, Validators.maxLength(NATIONALITY_MAX_LENGTH)]],
    address: ['', [Validators.required, Validators.maxLength(ADDRESS_MAX_LENGTH)]],
    city: ['', [Validators.required, Validators.maxLength(CITY_MAX_LENGTH)]],
    previousSchool: ['', Validators.maxLength(PREVIOUS_SCHOOL_MAX_LENGTH)],
    guardianPhone: ['', [Validators.required, phoneValidator]],
    /** The deadline for missing non-critical documents, as yyyy-MM-dd. Required only while such a document is missing (EDP-29). */
    provisionalUntil: [''],
  });

  /** Checklist documents the picked enquiry has not received. A missing critical one refuses the enrolment. */
  protected readonly missingCritical = signal<readonly string[]>([]);
  /** Missing non-critical documents: the child is enrolled as provisional with a deadline. */
  protected readonly missingOptional = signal<readonly string[]>([]);
  protected readonly provisionalRequired = computed(() => this.missingOptional().length > 0);
  /** Today as yyyy-MM-dd in UTC, the server's day. A deadline must be after it. */
  protected readonly todayKey = new Date().toISOString().slice(0, 10);
  /** The earliest deadline: tomorrow in UTC. */
  protected readonly minDeadline = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString().slice(0, 10);

  protected readonly enquiries = signal<readonly AdmissionEnquiryDto[]>([]);
  protected readonly genders = Object.values(Gender);
  protected readonly fatherMax = FATHER_NAME_MAX_LENGTH;
  protected readonly nationalityMax = NATIONALITY_MAX_LENGTH;
  protected readonly addressMax = ADDRESS_MAX_LENGTH;
  protected readonly cityMax = CITY_MAX_LENGTH;
  protected readonly previousMax = PREVIOUS_SCHOOL_MAX_LENGTH;
  protected readonly genderLabel = genderLabel;
  /** Enquiries that can still be approved: not yet enrolled, rejected or closed (EDP-28). */
  protected readonly openEnquiries = computed(() =>
    this.enquiries().filter(
      (e) => e.status !== EnquiryStatus.Enrolled && e.status !== EnquiryStatus.Closed && e.status !== EnquiryStatus.Rejected,
    ),
  );
  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  /** Full classes on the enquiry's campus, which a child can join the waitlist of (EDP-29). */
  protected readonly fullOfferings = signal<readonly ClassOfferingDto[]>([]);
  /** The children waiting for the chosen full class, in line order. */
  protected readonly waitlist = signal<readonly ClassWaitlistEntryDto[]>([]);
  protected readonly rejectMax = ENQUIRY_CLOSING_REASON_MAX_LENGTH;

  /** The two ways a school ends an enquiry: the family withdrew (Closed) or the school declines (Rejected). */
  protected readonly outcomes = { closed: EnquiryStatus.Closed, rejected: EnquiryStatus.Rejected };

  protected readonly rejectForm = inject(FormBuilder).nonNullable.group({
    enquiryId: ['', Validators.required],
    outcome: ['' as EnquiryStatus | '', Validators.required],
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
      code: e.code,
      nextFollowUpAt: e.nextFollowUpAt,
      enquiry: e,
    })),
  );

  /** The enquiry whose detail is open below the table (EDP-28). */
  protected readonly selected = signal<AdmissionEnquiryDto | null>(null);
  /** The open detail as a list, so the detail component is rebuilt for each enquiry picked. */
  protected readonly selectedList = computed(() => (this.selected() ? [this.selected()!] : []));

  /** The staff the officer filter offers: those assigned to a campus the user may view (EDP-28). */
  protected readonly officers = signal<readonly EnquiryOfficerDto[]>([]);
  /**
   * The grade's name in the user's language, or nothing when there is none. The generated client types an optional grade
   * as an object, but the value it holds is the enum's name.
   */
  protected levelLabel(level: unknown): string {
    return level ? classLevelLabel(level as ClassLevel) : '';
  }

  /** The filters of the enquiries table (EDP-28). Every filter is optional, and the server applies them together. */
  protected readonly filterForm = inject(FormBuilder).nonNullable.group({
    level: ['' as ClassLevel | ''],
    status: ['' as EnquiryStatus | ''],
    channel: ['' as EnquiryChannel | ''],
    officer: [''],
    from: [''],
    to: [''],
  });
  /** The end of the submitted-date range is before its start. The server refuses it, so the form says so first. */
  protected readonly rangeInvalid = signal(false);
  protected readonly levels = Object.values(ClassLevel);
  protected readonly statuses = Object.values(EnquiryStatus);
  protected readonly channels = Object.values(EnquiryChannel);

  /** The next follow-up date and the row's buttons, defined in the page's template (EDP-28, EDP-29). */
  private readonly parentCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('parentCell');
  private readonly nextCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('nextCell');
  private readonly actionsCell = viewChild.required<TemplateRef<{ $implicit: EnquiryRow }>>('actionsCell');
  private readonly document = inject(DOCUMENT);

  protected readonly columns = computed<DataTableColumn<EnquiryRow>[]>(() => [
    { key: 'code', header: $localize`:@@admissions.colCode:Enquiry code`, valueFn: (r) => r.code },
    { key: 'child', header: $localize`:@@admissions.colChild:Child`, valueFn: (r) => r.child },
    { key: 'level', header: $localize`:@@admissions.colGrade:Grade`, valueFn: (r) => this.levelLabel(r.enquiry.level) },
    { key: 'campus', header: $localize`:@@admissions.colCampus:Campus`, valueFn: (r) => r.enquiry.campusName },
    { key: 'parent', header: $localize`:@@admissions.colParentPhone:Parent and phone`, valueFn: (r) => `${r.parent} ${r.phone}`, cell: this.parentCell() },
    { key: 'channel', header: $localize`:@@admissions.colChannel:Channel`, valueFn: (r) => r.channel },
    { key: 'status', header: $localize`:@@admissions.colStatus:Status`, valueFn: (r) => r.status },
    { key: 'officer', header: $localize`:@@admissions.colOfficer:Officer`, valueFn: (r) => r.enquiry.assignedOfficerName ?? '' },
    { key: 'next', header: $localize`:@@admissions.colNextFollowUp:Next follow-up`, sortable: false, cell: this.nextCell() },
    { key: 'actions', header: $localize`:@@admissions.colActions:Actions`, sortable: false, cell: this.actionsCell() },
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

  private readonly linkedCampusId = requestedCampusId();

  ngOnInit(): void {
    if (this.linkedCampusId) {
      this.campusScope.select(this.linkedCampusId);
    }
    this.loadOfficers();
    this.load();
  }

  /** The children admitted provisionally on the selected campus, with the date by which their documents must arrive (EDP-29). */
  protected readonly provisional = signal<readonly ProvisionalEnrolmentDto[]>([]);
  protected readonly provisionalColumns: DataTableColumn<ProvisionalEnrolmentDto>[] = [
    { key: 'child', header: $localize`:@@admissions.provisionalChild:Child`, valueFn: (r) => r.studentName },
    { key: 'class', header: $localize`:@@admissions.provisionalClass:Class`, valueFn: (r) => r.academicYear },
    { key: 'due', header: $localize`:@@admissions.provisionalDue:Documents due by`, valueFn: (r) => dateKey(fromApiDate(r.provisionalUntil)) },
    {
      key: 'status',
      header: $localize`:@@admissions.provisionalStatus:Status`,
      valueFn: (r) => (r.isOverdue ? $localize`:@@admissions.provisionalOverdue:Overdue` : $localize`:@@admissions.provisionalOpen:Open`),
    },
  ];

  /** The provisional list of the selected campus. A campus that is not chosen shows none. */
  private loadProvisional(): void {
    const campusId = this.campusScope.selectedId();
    if (!campusId) {
      this.provisional.set([]);
      return;
    }
    this.provisionalClient.getProvisional(campusId).subscribe({
      next: (list) => this.provisional.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.loadProvisional();
    this.loadEnquiries();
  }

  /** A user who may not view any campus gets an empty list; the enquiries themselves still load. */
  private loadOfficers(): void {
    this.client.getOfficers(undefined).subscribe({
      next: (list) => this.officers.set(list),
      error: () => this.officers.set([]),
    });
  }

  protected readonly toPickerDate = toPickerDate;

  protected chooseDate(control: FormControl<string>, date: Date | null): void {
    control.setValue(fromPickerDate(date));
    this.loadEnquiries();
  }

  /** Loads the enquiries the filters choose. An empty filter is not sent. */
  protected loadEnquiries(): void {
    const value = this.filterForm.getRawValue();
    const from = value.from ? new Date(value.from) : undefined;
    const to = value.to ? new Date(value.to) : undefined;
    this.rangeInvalid.set(!!from && !!to && to < from);
    if (this.rangeInvalid()) {
      return;
    }
    this.client
      .getEnquiries(undefined, undefined, value.level || undefined, value.status || undefined, value.channel || undefined, value.officer || undefined, from, to)
      .subscribe({
        next: (list) => {
          this.enquiries.set(list);
          // The open detail shows the change that was just saved (officer, status).
          this.selected.update((open) => (open ? (list.find((e) => e.id === open.id) ?? open) : null));
        },
        error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
      });
  }

  protected clearFilters(): void {
    this.filterForm.reset({ level: '', status: '', channel: '', officer: '', from: '', to: '' });
    this.loadEnquiries();
  }

  protected openDetail(row: EnquiryRow): void {
    this.selected.set(row.enquiry);
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.form.reset({ channel: EnquiryChannel.Phone, childName: '', dateOfBirth: '', level: '', parentName: '', phone: '', message: '' });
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
          dateOfBirth: localDate(value.dateOfBirth),
          level: value.level as unknown as CreateAdmissionEnquiryCommand['level'],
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
    this.householdPreview.set(null);
    this.waitlist.set([]);
    this.enrolErrors.set([]);
    this.offerings.set([]);
    this.enrolForm.reset({ enquiryId: '', classOfferingId: '', firstName: '', middleName: '', lastName: '' });
    this.adding.set(false);
    this.enrolling.set(true);
  }

  /** The household the child would join on approval (EDP-29). A failed read shows nothing; the server still checks the approval. */
  protected readonly householdPreview = signal<EnrolmentPreviewDto | null>(null);

  private loadHouseholdPreview(enquiryId: string): void {
    this.householdPreview.set(null);
    this.client.getEnrolmentPreview(enquiryId).subscribe({
      next: (preview) => this.householdPreview.set(preview),
      error: () => this.householdPreview.set(null),
    });
  }

  /** Fills the names from the child's name and lists the campus's classes that still have a seat. */
  protected pickEnquiry(enquiryId: string): void {
    this.loadHouseholdPreview(enquiryId);
    const enquiry = this.openEnquiries().find((e) => e.id === enquiryId);
    if (!enquiry) {
      return;
    }

    const [first = '', ...rest] = enquiry.childName.trim().split(/\s+/);
    this.enrolForm.patchValue({
      enquiryId,
      classOfferingId: '',
      firstName: first,
      middleName: '',
      lastName: rest.join(' '),
      fatherName: enquiry.parentName,
      guardianPhone: enquiry.phone,
    });
    this.documentsClient.getDocuments(enquiryId).subscribe({
      next: (documents) => this.applyChecklist(documents),
      error: (err) => this.enrolErrors.set(problemMessages(err)),
    });
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (list) => {
        const campusClasses = list.filter((o) => o.campusId === enquiry.campusId);
        this.offerings.set(campusClasses.filter((o) => o.seatsAvailable > 0));
        this.fullOfferings.set(campusClasses.filter((o) => o.seatsAvailable === 0));
      },
      error: (err) => this.enrolErrors.set(problemMessages(err)),
    });
  }

  /** Shows which checklist documents are missing and makes the deadline required while a non-critical one is. */
  private applyChecklist(documents: readonly EnquiryDocumentStatusDto[]): void {
    const missing = documents.filter((d) => !d.received);
    this.missingCritical.set(missing.filter((d) => d.isCritical).map((d) => d.name));
    this.missingOptional.set(missing.filter((d) => !d.isCritical).map((d) => d.name));

    const deadline = this.enrolForm.controls.provisionalUntil;
    deadline.setValidators(this.provisionalRequired() ? [Validators.required, this.futureDeadline] : []);
    deadline.updateValueAndValidity();
  }

  /** The deadline must be after today, the same rule the server applies. */
  private readonly futureDeadline = (control: AbstractControl): ValidationErrors | null =>
    control.value && control.value <= this.todayKey ? { past: true } : null;

  protected enrol(): void {
    if (this.enrolForm.invalid) {
      this.enrolForm.markAllAsTouched();
      return;
    }

    if (this.missingCritical().length > 0) {
      // The server refuses this too. Stopping here shows the reason before a request is sent.
      const list = this.missingCritical().join(', ');
      this.enrolErrors.set([$localize`:@@admissions.criticalMissing:A critical document is missing: ${list}:list:. The child cannot be enrolled until it is received.`]);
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
          dateOfBirth: localDate(value.dateOfBirth),
          gender: value.gender as Gender,
          fatherName: value.fatherName.trim(),
          nationality: value.nationality.trim(),
          address: value.address.trim(),
          city: value.city.trim(),
          previousSchool: value.previousSchool.trim() || undefined,
          guardianPhone: value.guardianPhone.trim(),
          provisionalUntil: value.provisionalUntil ? localDate(value.provisionalUntil) : undefined,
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
    this.rejectForm.reset({ enquiryId: '', outcome: '', reason: '' });
    this.adding.set(false);
    this.enrolling.set(false);
    this.rejecting.set(true);
  }

  /** Closes the enquiry with the reason the school gave. The server requires the reason, and so does this form. */
  protected reject(): void {
    const value = this.rejectForm.getRawValue();
    const outcome = value.outcome;
    if (this.rejectForm.invalid || !outcome || !value.reason.trim()) {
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
          status: outcome,
          closingReason: value.reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.rejectBusy.set(false);
          this.rejecting.set(false);
          this.toast.success(
            outcome === EnquiryStatus.Closed
              ? $localize`:@@admissions.closedDone:Enquiry closed.`
              : $localize`:@@admissions.rejectedDone:Enquiry rejected.`,
          );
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
