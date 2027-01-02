import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusesClient,
  CreateVehicleCommand,
  ModuleCode,
  StaffProfilesClient,
  TransportClient,
  UpdateVehicleCommand,
  VehicleDto,
} from '../../web-api-client';
import { fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { deleteVehicleQuestion, NOT_BLANK, PLATE_MAX_LENGTH, SEAT_CAPACITY_MAX, SEAT_CAPACITY_MIN } from './transport.logic';

interface CrewOption {
  readonly id: string;
  readonly name: string;
}

/**
 * Adds or edits a vehicle with its driver and conductor in one save. Seven fields, so it is a page and not a dialog
 * (ADR-024). The server checks the crew's clearances and refuses the whole save when one is missing.
 */
@Component({
  selector: 'app-vehicle-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    AppIconComponent,
    FormPageComponent,
    FormSectionComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vehicle-form.page.html',
})
export class VehicleFormPage implements HasUnsavedChanges {
  private readonly transport = inject(TransportClient);
  private readonly staffClient = inject(StaffProfilesClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly route = inject(ActivatedRoute, { optional: true })?.snapshot;
  private readonly dialogRef = inject<MatDialogRef<VehicleFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly dialogData = inject<{ vehicleId?: string; campusId?: string | null } | null>(MAT_DIALOG_DATA, { optional: true });

  /** The vehicle to edit, or null to add one. */
  protected readonly id = this.dialogData?.vehicleId ?? this.route?.paramMap.get('vehicleId') ?? null;
  protected readonly heading = this.id ? $localize`:@@transport.form.editVehicleTitle:Edit vehicle` : $localize`:@@transport.form.vehicleTitle:Add a vehicle`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@transport.breadcrumb:Transport`, route: '/transport' },
    { label: this.heading },
  ];
  protected readonly plateMax = PLATE_MAX_LENGTH;
  protected readonly seatMin = SEAT_CAPACITY_MIN;
  protected readonly seatMax = SEAT_CAPACITY_MAX;

  protected readonly vehicle = signal<VehicleDto | null>(null);
  protected readonly subtitle = computed(() => this.vehicle()?.plateNumber ?? $localize`:@@form.requiredHint:Fields marked * are required.`);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  private readonly staff = signal<readonly CrewOption[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly canDelete = computed(() => this.vehicle() !== null && this.rights.can(ModuleCode.Transport, AccessRight.Delete));
  /** The staff to choose from. The current crew is always listed, even when the staff list has no row for them. */
  protected readonly drivers = computed(() => this.withCurrent(this.vehicle()?.driverId, this.vehicle()?.driverName));
  protected readonly conductors = computed(() => this.withCurrent(this.vehicle()?.conductorId, this.vehicle()?.conductorName));

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', Validators.required],
    plateNumber: ['', [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(PLATE_MAX_LENGTH)]],
    seatCapacity: [null as number | null, [Validators.required, Validators.min(SEAT_CAPACITY_MIN), Validators.max(SEAT_CAPACITY_MAX)]],
    fitnessExpiry: [null as Date | null, Validators.required],
    insuranceExpiry: [null as Date | null, Validators.required],
    driverId: [''],
    conductorId: [''],
  });

  constructor() {
    this.campusesClient.getCampuses().subscribe({
      next: (list) => this.campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name }))),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
    if (this.id) {
      this.form.controls.campusId.disable();
      this.loadVehicle(this.id);
    } else {
      this.chooseCampus((this.dialogData?.campusId ?? this.route?.queryParamMap.get('campusId') ?? ''));
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** The crew comes from the campus, so another campus empties the choice. */
  protected campusChanged(campusId: string): void {
    this.form.patchValue({ driverId: '', conductorId: '' });
    this.loadStaff(campusId);
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/transport'], { queryParams: { campusId: this.form.getRawValue().campusId || null } });
  }

  protected save(): void {
    if (this.busy() || (this.id !== null && this.vehicle() === null) || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const fields = {
      plateNumber: value.plateNumber.trim(),
      seatCapacity: value.seatCapacity ?? undefined,
      fitnessExpiry: value.fitnessExpiry ?? undefined,
      insuranceExpiry: value.insuranceExpiry ?? undefined,
      driverId: value.driverId || undefined,
      conductorId: value.conductorId || undefined,
    };
    if (this.id) {
      this.send(this.transport.updateVehicle(undefined, this.id, new UpdateVehicleCommand({ vehicleId: this.id, ...fields })), $localize`:@@transport.saved.vehicleChanged:The vehicle is saved.`);
    } else {
      this.send(this.transport.createVehicle(undefined, new CreateVehicleCommand({ campusId: value.campusId, ...fields })), $localize`:@@transport.saved.vehicle:The vehicle is added.`);
    }
  }

  protected confirmDelete(vehicle: VehicleDto): void {
    this.confirmation.ask(deleteVehicleQuestion(vehicle.plateNumber)).subscribe((confirmed) => {
      if (confirmed) {
        this.send(this.transport.deleteVehicle(undefined, vehicle.id), $localize`:@@transport.vehicleRemoved:The vehicle is deleted.`);
      }
    });
  }

  private send(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(done);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private loadVehicle(id: string): void {
    this.transport.getVehicles(undefined, undefined).subscribe({
      next: (vehicles) => {
        const vehicle = vehicles.find((item) => item.id === id);
        if (!vehicle) {
          this.errors.set([$localize`:@@transport.vehicleNotFound:This vehicle was not found. It may have been deleted.`]);
          return;
        }
        this.vehicle.set(vehicle);
        this.form.reset({
          campusId: vehicle.campusId,
          plateNumber: vehicle.plateNumber,
          seatCapacity: vehicle.seatCapacity,
          fitnessExpiry: fromApiDate(vehicle.fitnessExpiry),
          insuranceExpiry: fromApiDate(vehicle.insuranceExpiry),
          driverId: vehicle.driverId ?? '',
          conductorId: vehicle.conductorId ?? '',
        });
        this.loadStaff(vehicle.campusId);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private chooseCampus(campusId: string): void {
    this.form.controls.campusId.setValue(campusId);
    if (campusId) {
      this.loadStaff(campusId);
    }
  }

  private loadStaff(campusId: string): void {
    this.staff.set([]);
    this.staffClient.getStaffProfiles(undefined, campusId).subscribe({
      next: (staff) => {
        // The reader may have chosen another campus meanwhile; its own answer fills the list.
        if (this.form.getRawValue().campusId === campusId) {
          this.staff.set(staff.map((member) => ({ id: member.personId ?? '', name: `${member.firstName} ${member.lastName}` })));
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private withCurrent(id: string | undefined, name: string | undefined): readonly CrewOption[] {
    const staff = this.staff();
    return !id || staff.some((member) => member.id === id) ? staff : [{ id, name: name ?? '' }, ...staff];
  }
}
