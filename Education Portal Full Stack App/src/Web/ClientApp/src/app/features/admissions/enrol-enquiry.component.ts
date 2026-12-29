import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { phoneValidator } from '../../shared/validation/contact-validators';
import {
  AdmissionEnquiryDto,
  AdmissionsClient,
  ApproveAndEnrolEnquiryCommand,
  ClassOfferingDto,
  ClassOfferingsClient,
  ClassWaitlistEntryDto,
  EnquiryDocumentsClient,
  EnquiryDocumentStatusDto,
  EnrolmentPreviewDto,
  Gender,
  JoinClassWaitlistCommand,
} from '../../web-api-client';
import {
  ADDRESS_MAX_LENGTH,
  CITY_MAX_LENGTH,
  FATHER_NAME_MAX_LENGTH,
  genderLabel,
  NATIONALITY_MAX_LENGTH,
  PREVIOUS_SCHOOL_MAX_LENGTH,
} from '../academics/student-admission.page';
import { localDate } from './calendar-day';
import { enquiryLevelLabel } from './enquiry-level-label';
import { STUDENT_NAME_MAX_LENGTH } from './enquiry-limits';

/** Approves an open enquiry and enrols the child in a class, or puts the child on a full class's waitlist (EDP-29). */
@Component({
  selector: 'app-enrol-enquiry',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enrol-enquiry.component.html',
  styleUrl: './admissions.css',
})
export class EnrolEnquiryComponent {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly documentsClient = inject(EnquiryDocumentsClient);

  /** The enquiries that can still be approved. */
  readonly enquiries = input.required<readonly AdmissionEnquiryDto[]>();
  readonly done = output<void>();
  readonly cancelled = output<void>();

  protected readonly levelLabel = enquiryLevelLabel;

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

  protected readonly genders = Object.values(Gender);
  protected readonly fatherMax = FATHER_NAME_MAX_LENGTH;
  protected readonly nationalityMax = NATIONALITY_MAX_LENGTH;
  protected readonly addressMax = ADDRESS_MAX_LENGTH;
  protected readonly cityMax = CITY_MAX_LENGTH;
  protected readonly previousMax = PREVIOUS_SCHOOL_MAX_LENGTH;
  protected readonly genderLabel = genderLabel;
  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  /** Full classes on the enquiry's campus, which a child can join the waitlist of (EDP-29). */
  protected readonly fullOfferings = signal<readonly ClassOfferingDto[]>([]);
  /** The children waiting for the chosen full class, in line order. */
  protected readonly waitlist = signal<readonly ClassWaitlistEntryDto[]>([]);
  protected readonly enrolBusy = signal(false);
  protected readonly enrolErrors = signal<readonly string[]>([]);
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
    const enquiry = this.enquiries().find((e) => e.id === enquiryId);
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
          this.toast.success($localize`:@@admissions.enrolled:Student enrolled.`);
          this.done.emit();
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
          this.toast.success($localize`:@@admissions.waitlisted:Child added to the waitlist.`);
          this.done.emit();
        },
        error: (err) => {
          this.enrolBusy.set(false);
          this.enrolErrors.set(problemMessages(err));
        },
      });
  }
}
