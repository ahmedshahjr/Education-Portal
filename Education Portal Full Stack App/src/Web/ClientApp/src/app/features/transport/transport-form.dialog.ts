import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ToastService } from '../../shared/services/toast.service';
import { toApiTime } from '../academic-calendar/academic-calendar.logic';
import {
  AddRouteStopCommand,
  AssignRouteVehicleCommand,
  CreateTransportRouteCommand,
  CreateVehicleCommand,
  ReportRouteDelayCommand,
  UpdateTransportRouteCommand,
  TransportClient,
  TransportRouteDto,
  VehicleDto,
} from '../../web-api-client';
import {
  DELAY_MAX_MINUTES,
  DELAY_MIN_MINUTES,
  DELAY_REASON_MAX_LENGTH,
  NOT_BLANK,
  PLATE_MAX_LENGTH,
  ROUTE_NAME_MAX_LENGTH,
  SEAT_CAPACITY_MAX,
  SEAT_CAPACITY_MIN,
  STOP_NAME_MAX_LENGTH,
  STOP_SEQUENCE_MAX,
  STOP_MONTHLY_FEE_MAX,
  STOP_MONTHLY_FEE_MIN,
  STOP_SEQUENCE_MIN,
  TransportFormKind,
} from './transport.logic';

/** What the dialog needs to open one form. The campus and the route are the ones the list page has selected. */
export interface TransportFormData {
  readonly kind: TransportFormKind;
  readonly campuses: readonly CampusOption[];
  readonly campusId: string | null;
  readonly routeId: string | null;
  readonly routes: readonly TransportRouteDto[];
  readonly vehicles: readonly VehicleDto[];
}

/** The controls each form uses. A control that a form does not show is disabled, so it does not block the form. */
const CONTROLS_BY_KIND: Record<TransportFormKind, readonly string[]> = {
  vehicle: ['campusId', 'plateNumber', 'seatCapacity', 'fitnessExpiry', 'insuranceExpiry'],
  route: ['campusId', 'name'],
  stop: ['name', 'pickupTime', 'dropOffTime', 'sequence', 'monthlyFee'],
  assignVehicle: ['vehicleId'],
  delay: ['delayMinutes', 'reason'],
  rename: ['name'],
};

/**
 * The transport forms (EDP-71): add a vehicle, add a route, add a stop to a route, put a vehicle on a route and report a route delay.
 * Each form is small enough for a dialog (ADR-024). The forms mirror the server's limits; the server checks every rule again.
 */
@Component({
  selector: 'app-transport-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport-form.dialog.html',
  styleUrl: './transport-form.dialog.css',
})
export class TransportFormDialog {
  protected readonly data = inject<TransportFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TransportFormDialog, boolean>>(MatDialogRef);
  private readonly transport = inject(TransportClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly saving = signal(false);
  protected readonly plateMax = PLATE_MAX_LENGTH;
  protected readonly routeNameMax = ROUTE_NAME_MAX_LENGTH;
  protected readonly stopNameMax = STOP_NAME_MAX_LENGTH;
  protected readonly reasonMax = DELAY_REASON_MAX_LENGTH;
  protected readonly seatMin = SEAT_CAPACITY_MIN;
  protected readonly seatMax = SEAT_CAPACITY_MAX;
  protected readonly sequenceMin = STOP_SEQUENCE_MIN;
  protected readonly sequenceMax = STOP_SEQUENCE_MAX;
  protected readonly feeMin = STOP_MONTHLY_FEE_MIN;
  protected readonly feeMax = STOP_MONTHLY_FEE_MAX;
  protected readonly delayMin = DELAY_MIN_MINUTES;
  protected readonly delayMax = DELAY_MAX_MINUTES;

  protected readonly form = this.formBuilder.group({
    campusId: this.formBuilder.nonNullable.control(this.data.campusId ?? '', Validators.required),
    plateNumber: this.formBuilder.nonNullable.control('', [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(PLATE_MAX_LENGTH)]),
    seatCapacity: this.formBuilder.nonNullable.control(SEAT_CAPACITY_MIN, [
      Validators.required,
      Validators.min(SEAT_CAPACITY_MIN),
      Validators.max(SEAT_CAPACITY_MAX),
    ]),
    fitnessExpiry: this.formBuilder.control<Date | null>(null, Validators.required),
    insuranceExpiry: this.formBuilder.control<Date | null>(null, Validators.required),
    name: this.formBuilder.nonNullable.control('', [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(ROUTE_NAME_MAX_LENGTH)]),
    pickupTime: this.formBuilder.nonNullable.control('', Validators.required),
    dropOffTime: this.formBuilder.nonNullable.control(''),
    sequence: this.formBuilder.nonNullable.control(STOP_SEQUENCE_MIN, [
      Validators.required,
      Validators.min(STOP_SEQUENCE_MIN),
      Validators.max(STOP_SEQUENCE_MAX),
    ]),
    monthlyFee: this.formBuilder.nonNullable.control(STOP_MONTHLY_FEE_MIN, [Validators.required, Validators.min(STOP_MONTHLY_FEE_MIN), Validators.max(STOP_MONTHLY_FEE_MAX)]),
    vehicleId: this.formBuilder.nonNullable.control('', Validators.required),
    delayMinutes: this.formBuilder.nonNullable.control(DELAY_MIN_MINUTES, [
      Validators.required,
      Validators.min(DELAY_MIN_MINUTES),
      Validators.max(DELAY_MAX_MINUTES),
    ]),
    reason: this.formBuilder.nonNullable.control('', Validators.maxLength(DELAY_REASON_MAX_LENGTH)),
  });

  constructor() {
    const used = CONTROLS_BY_KIND[this.data.kind];
    for (const name of Object.keys(this.form.controls) as (keyof typeof this.form.controls)[]) {
      if (!used.includes(name)) {
        this.form.controls[name].disable({ emitEvent: false });
      }
    }
    if (this.data.kind === 'rename') {
      this.form.controls.name.setValue(this.data.routes.find((r) => r.id === this.data.routeId)?.name ?? '');
    }
  }

  protected get heading(): string {
    switch (this.data.kind) {
      case 'vehicle':
        return $localize`:@@transport.form.vehicleTitle:Add a vehicle`;
      case 'route':
        return $localize`:@@transport.form.routeTitle:Add a route`;
      case 'stop':
        return $localize`:@@transport.form.stopTitle:Add a stop`;
      case 'assignVehicle':
        return $localize`:@@transport.form.assignTitle:Put a vehicle on the route`;
      case 'delay':
        return $localize`:@@transport.form.delayTitle:Report a delay`;
      case 'rename':
        return $localize`:@@transport.form.renameTitle:Rename the route`;
      default:
        throw new Error(`Unknown transport form kind: ${String(this.data.kind)}`);
    }
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const request = this.request();
    this.saving.set(true);
    request.subscribe({
      next: () => {
        this.toast.success(this.doneMessage());
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  private request(): Observable<unknown> {
    const v = this.form.getRawValue();
    const routeId = this.data.routeId ?? '';
    switch (this.data.kind) {
      case 'vehicle':
        return this.transport.createVehicle(
          undefined,
          new CreateVehicleCommand({
            campusId: v.campusId,
            plateNumber: v.plateNumber.trim(),
            seatCapacity: v.seatCapacity,
            fitnessExpiry: v.fitnessExpiry ?? undefined,
            insuranceExpiry: v.insuranceExpiry ?? undefined,
          }),
        );
      case 'route':
        return this.transport.createRoute(undefined, new CreateTransportRouteCommand({ campusId: v.campusId, name: v.name.trim() }));
      case 'stop':
        return this.transport.addStop(
          undefined,
          routeId,
          new AddRouteStopCommand({ routeId, name: v.name.trim(), pickupTime: toApiTime(v.pickupTime), dropOffTime: toApiTime(v.dropOffTime), sequence: v.sequence, monthlyFee: v.monthlyFee }),
        );
      case 'assignVehicle':
        return this.transport.assignVehicle(undefined, routeId, new AssignRouteVehicleCommand({ routeId, vehicleId: v.vehicleId }));
      case 'delay':
        return this.transport.reportDelay(
          undefined,
          routeId,
          new ReportRouteDelayCommand({ routeId, delayMinutes: v.delayMinutes, reason: v.reason.trim() || undefined }),
        );
      case 'rename':
        return this.transport.renameRoute(undefined, routeId, new UpdateTransportRouteCommand({ routeId, name: v.name.trim() }));
    }
  }

  private doneMessage(): string {
    switch (this.data.kind) {
      case 'vehicle':
        return $localize`:@@transport.saved.vehicle:The vehicle is added.`;
      case 'route':
        return $localize`:@@transport.saved.route:The route is added.`;
      case 'stop':
        return $localize`:@@transport.saved.stop:The stop is added.`;
      case 'assignVehicle':
        return $localize`:@@transport.saved.assign:The vehicle is on the route.`;
      case 'delay':
        return $localize`:@@transport.saved.delay:The delay is reported and the guardians are notified.`;
      case 'rename':
        return $localize`:@@transport.saved.rename:The route is renamed.`;
    }
  }
}
