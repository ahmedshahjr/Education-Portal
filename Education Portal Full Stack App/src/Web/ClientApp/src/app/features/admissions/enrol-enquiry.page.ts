import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, input, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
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
import { isFinished } from './enquiry-status';

/** Approves an open enquiry and enrols the child in a class, or puts the child on a full class's waitlist (EDP-29). */
@Component({
  selector: 'app-enrol-enquiry-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enrol-enquiry.page.html',
  styleUrl: './admissions.css',
})
export class EnrolEnquiryPage implements OnInit, HasUnsavedChanges {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly documentsClient = inject(EnquiryDocumentsClient);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The enquiry's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@admissions.title:Admission enquiries`, route: '/admissions' },
    { label: $localize`:@@admissions.enrolHeading:Approve and enrol` },
  ];
  protected readonly enquiry = signal<AdmissionEnquiryDto | null>(null);
  /** False for an enquiry that is already enrolled, closed or rejected: the server refuses its approval. */
  protected readonly canEnrol = computed(() => {
    const enquiry = this.enquiry();
    return enquiry !== null && !isFinished(enquiry.status);
  });

  protected readonly levelLabel = enquiryLevelLabel;

  protected readonly nameMax = STUDENT_NAME_MAX_LENGTH;

  protected readonly form = inject(FormBuilder).nonNullable.group({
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

  /** Checklist documents the enquiry has not received. A missing critical one refuses the enrolment. */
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
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The household the child would join on approval (EDP-29). A failed read shows nothing; the server still checks the approval. */
  protected readonly householdPreview = signal<EnrolmentPreviewDto | null>(null);

  ngOnInit(): void {
    this.client.getEnquiry(this.id()).subscribe({
      next: (enquiry) => {
        this.enquiry.set(enquiry);
        if (this.canEnrol()) {
          this.prepare(enquiry);
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/admissions']);
  }

  /** Fills what the enquiry already holds and lists the campus's classes, the ones with a free seat apart from the full ones. */
  private prepare(enquiry: AdmissionEnquiryDto): void {
    this.client.getEnrolmentPreview(enquiry.id).subscribe({
      next: (preview) => this.householdPreview.set(preview),
      error: () => this.householdPreview.set(null),
    });

    const [first = '', ...rest] = enquiry.childName.trim().split(/\s+/);
    this.form.patchValue({ firstName: first, lastName: rest.join(' '), fatherName: enquiry.parentName, guardianPhone: enquiry.phone });
    this.documentsClient.getDocuments(enquiry.id).subscribe({
      next: (documents) => this.applyChecklist(documents),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (list) => {
        const campusClasses = list.filter((o) => o.campusId === enquiry.campusId);
        this.offerings.set(campusClasses.filter((o) => o.seatsAvailable > 0));
        this.fullOfferings.set(campusClasses.filter((o) => o.seatsAvailable === 0));
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Shows which checklist documents are missing and makes the deadline required while a non-critical one is. */
  private applyChecklist(documents: readonly EnquiryDocumentStatusDto[]): void {
    const missing = documents.filter((d) => !d.received);
    this.missingCritical.set(missing.filter((d) => d.isCritical).map((d) => d.name));
    this.missingOptional.set(missing.filter((d) => !d.isCritical).map((d) => d.name));

    const deadline = this.form.controls.provisionalUntil;
    deadline.setValidators(this.provisionalRequired() ? [Validators.required, this.futureDeadline] : []);
    deadline.updateValueAndValidity();
  }

  /** The deadline must be after today, the same rule the server applies. */
  private readonly futureDeadline = (control: AbstractControl): ValidationErrors | null =>
    control.value && control.value <= this.todayKey ? { past: true } : null;

  protected save(): void {
    if (this.busy() || !this.canEnrol() || !readyToSave(this.form, this.host)) {
      return;
    }

    if (this.missingCritical().length > 0) {
      // The server refuses this too. Stopping here shows the reason before a request is sent.
      const list = this.missingCritical().join(', ');
      this.errors.set([$localize`:@@admissions.criticalMissing:A critical document is missing: ${list}:list:. The child cannot be enrolled until it is received.`]);
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .approveAndEnrol(
        this.id(),
        new ApproveAndEnrolEnquiryCommand({
          enquiryId: this.id(),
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
          this.form.markAsPristine();
          this.toast.success($localize`:@@admissions.enrolled:Student enrolled.`);
          this.back();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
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
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  /** Puts the child on the waitlist of a full class. The server refuses a class with a free seat. */
  protected joinWaitlist(): void {
    const value = this.form.getRawValue();
    if (this.busy() || !value.waitlistClassId) {
      return;
    }

    this.busy.set(true);
    this.errors.set([]);
    this.client
      .joinWaitlist(
        this.id(),
        new JoinClassWaitlistCommand({ enquiryId: this.id(), classOfferingId: value.waitlistClassId }),
      )
      .subscribe({
        next: () => {
          this.form.markAsPristine();
          this.toast.success($localize`:@@admissions.waitlisted:Child added to the waitlist.`);
          this.back();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }
}
