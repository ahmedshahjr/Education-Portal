import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  AdmissionStatus,
  CampusesClient,
  ClassLevel,
  ClassOfferingDto,
  ClassOfferingsClient,
  CreateClassOfferingCommand,
  UpdateClassOfferingCommand,
} from '../../web-api-client';
import { ADMISSION_STATUSES, admissionStatusLabel, CLASS_LEVELS, classLevelLabel } from '../school-page/school-page.labels';
import { ACADEMIC_YEAR_PATTERN, CURRENCY_PATTERN } from './class-offerings.logic';

/** The seats left cannot be more than the seats in total. */
function seatsValidator(group: AbstractControl): ValidationErrors | null {
  const total = group.get('seatsTotal')?.value as number | null;
  const available = group.get('seatsAvailable')?.value as number | null;
  return total !== null && available !== null && available > total ? { seats: true } : null;
}

/** Adds or edits a class offering of a campus. Ten fields, so it is a page and not a dialog (ADR-024). */
@Component({
  selector: 'app-class-offering-form-page',
  imports: [
    ReactiveFormsModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './class-offering-form.page.html',
})
export class ClassOfferingFormPage implements HasUnsavedChanges {
  private readonly client = inject(ClassOfferingsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  /** The campus the list was filtered to: a new offering starts with it, and the way back keeps it. */
  private readonly listCampusId = requestedCampusId();

  /** The offering to edit, or null to add one. */
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('offeringId');
  protected readonly heading = this.id
    ? $localize`:@@classOfferings.editHeading:Edit class offering`
    : $localize`:@@classOfferings.addHeading:Add a class offering`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@classOfferings.title:Class offerings`, route: '/class-offerings' },
    { label: this.heading },
  ];
  protected readonly levels = CLASS_LEVELS;
  protected readonly levelLabel = classLevelLabel;
  protected readonly statuses = ADMISSION_STATUSES;
  protected readonly statusLabel = admissionStatusLabel;

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  /** False while the offering to edit is not read yet, so nothing can be saved over it. */
  private readonly ready = signal(this.id === null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).group(
    {
      campusId: [this.listCampusId, Validators.required],
      level: [ClassLevel.Class1 as ClassLevel, Validators.required],
      academicYear: ['', [Validators.required, Validators.pattern(ACADEMIC_YEAR_PATTERN)]],
      monthlyFee: [0, [Validators.required, Validators.min(0)]],
      admissionFee: [null as number | null, Validators.min(0)],
      currencyCode: ['', [Validators.required, Validators.pattern(CURRENCY_PATTERN)]],
      seatsTotal: [0, [Validators.required, Validators.min(0)]],
      seatsAvailable: [0, [Validators.required, Validators.min(0)]],
      status: [AdmissionStatus.Open as AdmissionStatus, Validators.required],
      showFee: [true],
    },
    { validators: [seatsValidator] }
  );

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses.map((campus) => ({ id: campus.id, name: campus.name })));
        // A school with one campus has nothing to choose.
        if (this.id === null && campuses.length === 1) {
          this.form.controls.campusId.setValue(campuses[0].id);
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    if (this.id) {
      // An offering stays in its campus and class; to change those, delete it and add it again.
      this.form.controls.campusId.disable();
      this.form.controls.level.disable();
      this.loadOffering(this.id);
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/class-offerings'], { queryParams: { campusId: this.listCampusId } });
  }

  protected save(): void {
    if (this.busy() || !this.ready() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const details = {
      academicYear: value.academicYear?.trim() ?? '',
      monthlyFee: value.monthlyFee ?? 0,
      admissionFee: value.admissionFee ?? undefined,
      currencyCode: (value.currencyCode ?? '').trim().toUpperCase(),
      seatsTotal: value.seatsTotal ?? 0,
      seatsAvailable: value.seatsAvailable ?? 0,
      status: value.status ?? AdmissionStatus.Open,
      showFee: value.showFee ?? true,
    };
    const request: Observable<unknown> = this.id
      ? this.client.updateClassOffering(undefined, this.id, new UpdateClassOfferingCommand(details))
      : this.client.createClassOffering(
          undefined,
          new CreateClassOfferingCommand({ campusId: value.campusId ?? undefined, level: value.level ?? ClassLevel.Class1, ...details })
        );
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@classOfferings.saved:Class offering saved.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  /** The API has no read of one offering, so it is found in the list. */
  private loadOffering(id: string): void {
    this.client.getClassOfferings(undefined).subscribe({
      next: (offerings) => {
        const offering = offerings.find((row) => row.id === id);
        if (offering) {
          this.fill(offering);
        } else {
          this.errors.set([$localize`:@@classOfferings.notFound:This class offering was not found. It may have been deleted.`]);
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private fill(offering: ClassOfferingDto): void {
    this.form.reset({
      campusId: offering.campusId ?? null,
      level: offering.level,
      academicYear: offering.academicYear,
      monthlyFee: offering.monthlyFee,
      admissionFee: offering.admissionFee ?? null,
      currencyCode: offering.currencyCode,
      seatsTotal: offering.seatsTotal,
      seatsAvailable: offering.seatsAvailable,
      status: offering.status,
      showFee: offering.showFee,
    });
    this.ready.set(true);
  }
}
