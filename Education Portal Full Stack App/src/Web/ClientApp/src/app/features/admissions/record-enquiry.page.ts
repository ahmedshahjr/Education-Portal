import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { phoneValidator, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import { AdmissionsClient, ClassLevel, CreateAdmissionEnquiryCommand, EnquiryChannel } from '../../web-api-client';
import { localDate } from './calendar-day';
import { childAgeValidator } from './enquiry-age';
import { enquiryLevelLabel } from './enquiry-level-label';
import { ENQUIRY_MESSAGE_MAX_LENGTH, ENQUIRY_NAME_MAX_LENGTH } from './enquiry-limits';

/** Records an enquiry taken by phone or in person on the chosen campus (T-006.1). */
@Component({
  selector: 'app-record-enquiry-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-enquiry.page.html',
})
export class RecordEnquiryPage implements HasUnsavedChanges {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);

  private readonly campusScope = inject(CampusScopeService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@admissions.title:Admission enquiries`, route: '/admissions' },
    { label: $localize`:@@admissions.addHeading:Record an enquiry` },
  ];

  protected readonly childMax = ENQUIRY_NAME_MAX_LENGTH;
  protected readonly phoneMax = PHONE_MAX_LENGTH;
  protected readonly messageMax = ENQUIRY_MESSAGE_MAX_LENGTH;
  protected readonly levels = Object.values(ClassLevel);
  protected readonly levelLabel = enquiryLevelLabel;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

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

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/admissions']);
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }

    const campusId = this.campusScope.selectedId();
    if (!campusId) {
      this.errors.set([$localize`:@@admissions.campusRequired:Choose a campus in the top bar, then save the enquiry.`]);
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
          this.form.markAsPristine();
          this.toast.success($localize`:@@admissions.saved:Enquiry recorded.`);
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
