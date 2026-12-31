import { ChangeDetectionStrategy, Component, ElementRef, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AssignHostelWardenCommand, HostelClient, StaffProfileListItemDto, StaffProfilesClient } from '../../web-api-client';

/** What the warden dialog needs: the building and the campus whose staff can be picked. */
export interface HostelWardenData {
  readonly buildingId: string;
  readonly campusId: string;
}

/**
 * Names a member of staff as warden of a hostel building (EDP-72). The server accepts only a staff member with a verified police
 * clearance; any other choice is refused and shows in the dialog.
 */
@Component({
  selector: 'app-hostel-warden-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-warden.dialog.html',
})
export class HostelWardenDialog implements OnInit {
  protected readonly data = inject<HostelWardenData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<HostelWardenDialog, boolean>>(MatDialogRef);
  private readonly hostel = inject(HostelClient);
  private readonly staff = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly loadingStaff = signal(true);
  protected readonly staffOptions = signal<readonly StaffProfileListItemDto[]>([]);

  protected readonly form = this.formBuilder.nonNullable.group({
    staffId: ['', [Validators.required]],
  });

  ngOnInit(): void {
    this.staff.getStaffProfiles(null, this.data.campusId).subscribe({
      next: (people) => {
        this.staffOptions.set(people);
        this.loadingStaff.set(false);
      },
      error: (error: unknown) => {
        this.loadingStaff.set(false);
        this.toast.error(error);
      },
    });
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const body = new AssignHostelWardenCommand({ staffId: this.form.getRawValue().staffId });
    this.hostel.assignWarden(undefined, this.data.buildingId, body).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
