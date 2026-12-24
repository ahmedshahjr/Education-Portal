import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { AssignVehicleConductorCommand, AssignVehicleDriverCommand, StaffProfileListItemDto, StaffProfilesClient, TransportClient, VehicleDto } from '../../web-api-client';

/** What the driver dialog needs: the campus whose vehicles and staff it lists. */
export interface TransportDriverData {
  readonly campusId: string;
  readonly vehicles: readonly VehicleDto[];
  /** Which person the dialog sets: the driver (the default) or the conductor (EDP-71). */
  readonly role?: 'driver' | 'conductor';
}

/**
 * Sets the driver of a vehicle (EDP-71). The server checks the driver's licence and police clearance from HR and refuses a driver who
 * has not cleared them (CLEARANCE_REQUIRED); the dialog only lists the staff of the campus and sends the choice.
 */
@Component({
  selector: 'app-transport-driver-dialog',
  imports: [ReactiveFormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport-driver.dialog.html',
  styleUrl: './transport-driver.dialog.css',
})
export class TransportDriverDialog implements OnInit {
  protected readonly data = inject<TransportDriverData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TransportDriverDialog, boolean>>(MatDialogRef);
  private readonly transport = inject(TransportClient);
  private readonly staffClient = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly staff = signal<readonly StaffProfileListItemDto[]>([]);
  protected readonly isConductor = this.data.role === 'conductor';
  protected readonly saving = signal(false);

  protected readonly form = this.formBuilder.group({
    vehicleId: this.formBuilder.nonNullable.control('', Validators.required),
    driverId: this.formBuilder.nonNullable.control('', Validators.required),
  });

  ngOnInit(): void {
    this.staffClient.getStaffProfiles(undefined, this.data.campusId).subscribe({
      next: (staff) => this.staff.set(staff),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    this.saving.set(true);
    const request = this.isConductor
      ? this.transport.assignConductor(undefined, v.vehicleId, new AssignVehicleConductorCommand({ vehicleId: v.vehicleId, conductorId: v.driverId }))
      : this.transport.assignDriver(undefined, v.vehicleId, new AssignVehicleDriverCommand({ vehicleId: v.vehicleId, driverId: v.driverId }));
    request.subscribe({
      next: () => {
        this.toast.success(
          this.isConductor
            ? $localize`:@@transport.saved.conductor:The conductor is set for the vehicle.`
            : $localize`:@@transport.saved.driver:The driver is set for the vehicle.`,
        );
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }
}
