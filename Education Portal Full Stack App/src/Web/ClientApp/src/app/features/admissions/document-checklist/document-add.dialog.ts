import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { CreateSchoolDocumentCommand, SchoolDocumentsClient } from '../../../web-api-client';

/** The server's limit on a document name (SchoolDocument.NameMaxLength). */
const DOCUMENT_NAME_MAX_LENGTH = 100;

/** Adds a document to the school's admission checklist (EDP-29). */
@Component({
  selector: 'app-document-add-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatCheckboxModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './document-add.dialog.html',
})
export class DocumentAddDialog {
  private readonly dialogRef = inject<MatDialogRef<DocumentAddDialog, boolean>>(MatDialogRef);
  private readonly client = inject(SchoolDocumentsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly nameMax = DOCUMENT_NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(DOCUMENT_NAME_MAX_LENGTH)]],
    isCritical: [false],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { name, isCritical } = this.form.getRawValue();
    this.client.create(new CreateSchoolDocumentCommand({ name: name.trim(), isCritical })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
