import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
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
import { phoneValidator, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import { ToastService } from '../../shared/services/toast.service';
import { AdmissionEnquiryDto, AdmissionsClient, CreateAdmissionEnquiryCommand, EnquiryChannel } from '../../web-api-client';

/** The limits the server checks (AdmissionEnquiry), repeated here so the form says what is wrong before it is sent. */
export const ENQUIRY_NAME_MAX_LENGTH = 100;
export const ENQUIRY_MESSAGE_MAX_LENGTH = 1000;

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

  protected readonly enquiries = signal<readonly AdmissionEnquiryDto[]>([]);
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

  protected readonly columns: DataTableColumn<EnquiryRow>[] = [
    { key: 'child', header: $localize`:@@admissions.colChild:Child`, valueFn: (r) => r.child },
    { key: 'parent', header: $localize`:@@admissions.colParent:Parent`, valueFn: (r) => r.parent },
    { key: 'phone', header: $localize`:@@admissions.colPhone:Phone`, valueFn: (r) => r.phone },
    { key: 'status', header: $localize`:@@admissions.colStatus:Status`, valueFn: (r) => r.status },
  ];

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.client.getEnquiries(undefined).subscribe({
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

  protected cancel(): void {
    this.adding.set(false);
    this.errors.set([]);
  }
}
