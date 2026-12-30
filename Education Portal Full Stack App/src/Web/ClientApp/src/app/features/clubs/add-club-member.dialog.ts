import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { AddClubMemberCommand, ClubsClient, StudentDirectoryItemDto } from '../../web-api-client';

export interface AddClubMemberData {
  readonly clubId: string;
  /** The students of the club's campus who are not on the roster yet. */
  readonly students: readonly StudentDirectoryItemDto[];
}

/** Puts a student on the roster of a club (EDP-62). */
@Component({
  selector: 'app-add-club-member-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './add-club-member.dialog.html',
})
export class AddClubMemberDialog {
  protected readonly data = inject<AddClubMemberData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AddClubMemberDialog, boolean>>(MatDialogRef);
  private readonly clubs = inject(ClubsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({ studentId: ['', Validators.required] });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.clubs.addMember(undefined, this.data.clubId, new AddClubMemberCommand(this.form.getRawValue())).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
