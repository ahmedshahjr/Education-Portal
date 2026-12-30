import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import {
  CreateHostelBuildingCommand,
  CreateHostelRoomCommand,
  HostelBuildingDto,
  HostelClient,
  HostelRoomDto,
  SchoolGenderPolicy,
  UpdateHostelBuildingCommand,
  UpdateHostelRoomCommand,
} from '../../web-api-client';
import {
  GENDER_POLICIES,
  genderPolicyText,
  HOSTEL_BED_CAPACITY_MIN,
  HOSTEL_BUILDING_NAME_MAX_LENGTH,
  HOSTEL_MONTHLY_RATE_MIN,
  HOSTEL_ROOM_NUMBER_MAX_LENGTH,
} from './hostel.logic';

/** What the dialog needs. A building form has a campus; a room form has the building. An existing item means edit. */
export interface HostelFormData {
  readonly kind: 'building' | 'room';
  readonly campusId: string | null;
  readonly buildingId: string | null;
  readonly building: HostelBuildingDto | null;
  readonly room: Pick<HostelRoomDto, 'id' | 'roomNumber' | 'bedCapacity' | 'monthlyRate'> | null;
}

/**
 * Adds or edits a hostel building or room (EDP-72). The limits mirror the server; the server checks every rule again, so a
 * capacity below the beds in use or a duplicate name comes back and shows in the dialog.
 */
@Component({
  selector: 'app-hostel-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-form.dialog.html',
})
export class HostelFormDialog {
  protected readonly data = inject<HostelFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<HostelFormDialog, boolean>>(MatDialogRef);
  private readonly hostel = inject(HostelClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly policies = GENDER_POLICIES;
  protected readonly nameMax = HOSTEL_BUILDING_NAME_MAX_LENGTH;
  protected readonly roomNumberMax = HOSTEL_ROOM_NUMBER_MAX_LENGTH;
  protected readonly capacityMin = HOSTEL_BED_CAPACITY_MIN;
  protected readonly rateMin = HOSTEL_MONTHLY_RATE_MIN;
  protected readonly policyText = genderPolicyText;

  protected readonly form = this.formBuilder.nonNullable.group({
    name: [this.data.building?.name ?? '', [Validators.required, Validators.maxLength(HOSTEL_BUILDING_NAME_MAX_LENGTH)]],
    genderPolicy: [this.data.building?.genderPolicy ?? SchoolGenderPolicy.CoEducation, [Validators.required]],
    monthlyMessRate: [this.data.building?.monthlyMessRate ?? null as number | null, [Validators.min(HOSTEL_MONTHLY_RATE_MIN)]],
    roomNumber: [this.data.room?.roomNumber ?? '', [Validators.required, Validators.maxLength(HOSTEL_ROOM_NUMBER_MAX_LENGTH)]],
    bedCapacity: [this.data.room?.bedCapacity ?? HOSTEL_BED_CAPACITY_MIN, [Validators.required, Validators.min(HOSTEL_BED_CAPACITY_MIN)]],
    monthlyRate: [this.data.room?.monthlyRate ?? null as number | null, [Validators.min(HOSTEL_MONTHLY_RATE_MIN)]],
  });

  constructor() {
    // A control the form does not show is disabled, so it cannot block the form (the transport forms work the same way).
    if (this.isBuilding) {
      this.form.controls.roomNumber.disable();
      this.form.controls.bedCapacity.disable();
      this.form.controls.monthlyRate.disable();
    } else {
      this.form.controls.name.disable();
      this.form.controls.genderPolicy.disable();
      this.form.controls.monthlyMessRate.disable();
    }
  }

  protected get heading(): string {
    if (this.isBuilding) {
      return this.isEdit ? $localize`:@@hostel.form.editBuilding:Edit hostel building` : $localize`:@@hostel.form.addBuilding:Add hostel building`;
    }
    return this.isEdit ? $localize`:@@hostel.form.editRoom:Edit room` : $localize`:@@hostel.form.addRoom:Add room`;
  }

  protected get isBuilding(): boolean {
    return this.data.kind === 'building';
  }

  private get isEdit(): boolean {
    return this.isBuilding ? this.data.building !== null : this.data.room !== null;
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.submit(value).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private submit(value: { name: string; genderPolicy: SchoolGenderPolicy; monthlyMessRate: number | null; roomNumber: string; bedCapacity: number; monthlyRate: number | null }): Observable<unknown> {
    if (this.isBuilding) {
      const building = this.data.building;
      if (building) {
        const body = new UpdateHostelBuildingCommand({ name: value.name, genderPolicy: value.genderPolicy, monthlyMessRate: value.monthlyMessRate ?? undefined });
        return this.hostel.updateBuilding(undefined, building.id, body);
      }
      const body = new CreateHostelBuildingCommand({ campusId: this.data.campusId ?? '', name: value.name, genderPolicy: value.genderPolicy, monthlyMessRate: value.monthlyMessRate ?? undefined });
      return this.hostel.createBuilding(undefined, body);
    }
    const room = this.data.room;
    if (room) {
      const body = new UpdateHostelRoomCommand({ roomNumber: value.roomNumber, bedCapacity: value.bedCapacity, monthlyRate: value.monthlyRate ?? undefined });
      return this.hostel.updateRoom(undefined, room.id, body);
    }
    const body = new CreateHostelRoomCommand({ roomNumber: value.roomNumber, bedCapacity: value.bedCapacity, monthlyRate: value.monthlyRate ?? undefined });
    return this.hostel.createRoom(undefined, this.data.buildingId ?? '', body);
  }
}
