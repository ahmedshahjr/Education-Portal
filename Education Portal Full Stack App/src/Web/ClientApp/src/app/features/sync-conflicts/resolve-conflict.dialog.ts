import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ConflictResolution, ResolveSyncConflictCommand, SyncClient, SyncConflictDto } from '../../web-api-client';
import { resolutionLabel } from './sync-conflicts.labels';
import { RESOLUTION_NOTE_MAX_LENGTH, resolutionNoteValidator } from './sync-conflicts.logic';

/** Records how a sync conflict was settled, with a note (EDP-69). */
@Component({
  selector: 'app-resolve-conflict-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './resolve-conflict.dialog.html',
})
export class ResolveConflictDialog {
  protected readonly conflict = inject<SyncConflictDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ResolveConflictDialog, boolean>>(MatDialogRef);
  private readonly sync = inject(SyncClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly resolutions: readonly ConflictResolution[] = [
    ConflictResolution.KeepCloudVersion,
    ConflictResolution.KeepCampusVersion,
    ConflictResolution.MarkResolved,
  ];
  protected readonly resolutionText = resolutionLabel;
  protected readonly maxNote = RESOLUTION_NOTE_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    resolution: ['' as ConflictResolution | '', Validators.required],
    note: ['', resolutionNoteValidator],
  });

  protected save(): void {
    const { resolution, note } = this.form.getRawValue();
    if (this.busy() || !readyToSave(this.form, this.host) || resolution === '') {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    const { conflictId } = this.conflict;
    this.sync.resolveSyncConflict(conflictId, new ResolveSyncConflictCommand({ conflictId, resolution, reason: note.trim() })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
