import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { PhotoKind, SchoolPhotosClient } from '../../web-api-client';
import { checkPhoto, PHOTO_CAPTION_MAX_LENGTH, PHOTO_TYPES } from './photos.logic';
import { PHOTO_KINDS, photoKindLabel } from './school-page.labels';

export interface PhotoFormData {
  /** The place of the new photo in the gallery. */
  readonly sortOrder: number;
}

/** Adds one photo to the school's gallery, with its kind and a caption. */
@Component({
  selector: 'app-photo-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './photo-form.dialog.html',
  styleUrl: './school-page.css',
})
export class PhotoFormDialog {
  private readonly data = inject<PhotoFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<PhotoFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(SchoolPhotosClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly kinds = PHOTO_KINDS;
  protected readonly kindLabel = photoKindLabel;
  protected readonly captionMax = PHOTO_CAPTION_MAX_LENGTH;
  protected readonly accept = PHOTO_TYPES.join(',');
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    kind: [PhotoKind.Campus as PhotoKind, Validators.required],
    caption: ['', Validators.maxLength(PHOTO_CAPTION_MAX_LENGTH)],
    file: [null as File | null, Validators.required],
  });

  /** Keeps the chosen file when the server would take it, and says why not otherwise. */
  protected choose(picker: HTMLInputElement): void {
    const file = picker.files?.item(0) ?? null;
    picker.value = '';
    if (file === null) {
      return;
    }
    const problem = checkPhoto(file);
    this.errors.set(problem === null ? [] : [problem]);
    this.form.controls.file.setValue(problem === null ? file : null);
    this.form.controls.file.markAsDirty();
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { kind, caption, file } = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client.uploadSchoolPhoto(undefined, undefined, kind, caption.trim() || undefined, this.data.sortOrder, { data: file!, fileName: file!.name }).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
