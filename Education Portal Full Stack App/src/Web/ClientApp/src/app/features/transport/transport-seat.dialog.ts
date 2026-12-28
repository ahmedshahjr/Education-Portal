import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { AllocateStudentToStopCommand, RouteStopDto, StudentDirectoryItemDto, StudentsClient, TransportClient, StudentStatus } from '../../web-api-client';

/** What the seat dialog needs: the route, its stops and the campus whose students it lists. */
export interface TransportSeatData {
  readonly routeId: string;
  readonly campusId: string;
  readonly stops: readonly RouteStopDto[];
}

/**
 * Gives a student a seat on a route at one of its stops (EDP-71). The server refuses a route without a vehicle, a full vehicle and a
 * student who already holds a seat; the dialog only lists the students of the campus and sends the choice.
 */
@Component({
  selector: 'app-transport-seat-dialog',
  imports: [ReactiveFormsModule, MatButtonModule, MatDialogModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transport-seat.dialog.html',
  styleUrl: './transport-seat.dialog.css',
})
export class TransportSeatDialog implements OnInit {
  protected readonly data = inject<TransportSeatData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<TransportSeatDialog, boolean>>(MatDialogRef);
  private readonly transport = inject(TransportClient);
  private readonly studentsClient = inject(StudentsClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly saving = signal(false);

  protected readonly form = this.formBuilder.group({
    studentId: this.formBuilder.nonNullable.control('', Validators.required),
    stopId: this.formBuilder.nonNullable.control('', Validators.required),
  });

  ngOnInit(): void {
    this.studentsClient.getDirectory(undefined, this.data.campusId, StudentStatus.Active, undefined, undefined, undefined, undefined).subscribe({
      next: (students) => this.students.set(students),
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
    this.transport
      .allocateStudent(undefined, this.data.routeId, new AllocateStudentToStopCommand({ routeId: this.data.routeId, stopId: v.stopId, studentId: v.studentId }))
      .subscribe({
        next: () => {
          this.toast.success($localize`:@@transport.saved.seat:The student has a seat on the route.`);
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
