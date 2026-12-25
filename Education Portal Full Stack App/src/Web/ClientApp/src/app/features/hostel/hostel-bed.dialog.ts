import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { ToastService } from '../../shared/services/toast.service';
import { AllocateHostelBedCommand, HostelClient, TransferHostelBedCommand } from '../../web-api-client';
import type { HostelRoomRow } from './hostel.page';

/** A student the dialog can pick. The id is the student's person public id, the one the server expects. */
export interface HostelStudentOption {
  readonly id: string;
  readonly name: string;
}

/** `allocate` gives a bed in a room; `transfer` moves a boarder to another room with a free bed. */
export interface HostelBedData {
  readonly mode: 'allocate' | 'transfer';
  readonly rooms: readonly HostelRoomRow[];
  readonly currentRoomId: string | null;
  readonly students: readonly HostelStudentOption[];
  readonly studentId: string | null;
}

/** Turns a `yyyy-MM-dd` value of the date input into a local date, so the day is the one the user picked in every time zone. */
export function localDateFrom(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

/**
 * Gives a student a bed, or moves a boarder to another bed (EDP-72). Only rooms with a free bed are offered. The server checks
 * the gender policy, the campus, the module and the free beds again; a refusal is a validation error and is shown in the toast.
 */
@Component({
  selector: 'app-hostel-bed-dialog',
  imports: [ReactiveFormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-bed.dialog.html',
  styleUrl: './hostel-bed.dialog.css',
})
export class HostelBedDialog {
  protected readonly data = inject<HostelBedData>(MAT_DIALOG_DATA);
  protected readonly dialogRef = inject<MatDialogRef<HostelBedDialog, boolean>>(MatDialogRef);
  private readonly hostel = inject(HostelClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly saving = signal(false);

  /** The rooms that can take the student: a room with a free bed, and for a transfer, not the room the student is in. */
  protected readonly targetRooms = this.data.rooms.filter(
    (room) => room.occupied < room.bedCapacity && room.id !== (this.data.mode === 'transfer' ? this.data.currentRoomId : null),
  );

  protected readonly form = this.formBuilder.nonNullable.group({
    studentId: [this.data.studentId ?? '', [Validators.required]],
    roomId: ['', [Validators.required]],
    date: [new Date().toISOString().slice(0, 10), [Validators.required]],
  });

  get isTransfer(): boolean {
    return this.data.mode === 'transfer';
  }

  save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const date = localDateFrom(value.date);
    this.saving.set(true);
    this.submit(value.studentId, value.roomId, date).subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  private submit(studentId: string, roomId: string, date: Date): Observable<unknown> {
    if (this.isTransfer) {
      return this.hostel.transferBed(undefined, studentId, new TransferHostelBedCommand({ toRoomId: roomId, transferDate: date }));
    }
    return this.hostel.allocateBed(undefined, new AllocateHostelBedCommand({ roomId, studentId, startDate: date }));
  }
}
