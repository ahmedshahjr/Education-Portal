import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { resetForm } from '../../shared/forms/reset-form';
import { submitChange } from '../../shared/forms/submit-change';
import { ToastService } from '../../shared/services/toast.service';
import { AddLibraryBookCommand, LibraryClient } from '../../web-api-client';
import { AUTHOR_MAX_LENGTH, CATEGORY_MAX_LENGTH, ISBN_MAX_LENGTH, SHELF_MAX_LENGTH, TITLE_MAX_LENGTH, parseBarcodes } from './library.logic';

/** Adds a title with its copies to the catalogue of a campus (EDP-67). */
@Component({
  selector: 'app-library-book-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-book-form.component.html',
  styleUrl: './library.page.css',
})
export class LibraryBookFormComponent {
  private readonly library = inject(LibraryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  protected readonly saving = signal(false);

  /** The campus whose library is worked on. */
  readonly campusId = input.required<string>();
  /** The catalogue changed: whoever lists it must read it again. */
  readonly changed = output<void>();

  readonly addForm = this.formBuilder.nonNullable.group({
    isbn: ['', [Validators.maxLength(ISBN_MAX_LENGTH)]],
    title: ['', [Validators.required, Validators.maxLength(TITLE_MAX_LENGTH)]],
    author: ['', [Validators.required, Validators.maxLength(AUTHOR_MAX_LENGTH)]],
    category: ['', [Validators.required, Validators.maxLength(CATEGORY_MAX_LENGTH)]],
    shelfLocation: ['', [Validators.maxLength(SHELF_MAX_LENGTH)]],
    replacementCost: [0, [Validators.required, Validators.min(0)]],
    barcodes: ['', [Validators.required]],
  });

  protected readonly maxIsbn = ISBN_MAX_LENGTH;
  protected readonly maxTitle = TITLE_MAX_LENGTH;
  protected readonly maxAuthor = AUTHOR_MAX_LENGTH;
  protected readonly maxCategory = CATEGORY_MAX_LENGTH;
  protected readonly maxShelf = SHELF_MAX_LENGTH;

  addBook(formDirective?: FormGroupDirective): void {
    const barcodes = parseBarcodes(this.addForm.controls.barcodes.value);
    if (this.addForm.invalid || barcodes.length === 0) {
      this.addForm.markAllAsTouched();
      return;
    }

    const value = this.addForm.getRawValue();
    submitChange(this.library.addBook(new AddLibraryBookCommand({ campusId: this.campusId(), isbn: value.isbn.trim() || undefined, title: value.title, author: value.author, category: value.category, shelfLocation: value.shelfLocation || undefined, replacementCost: value.replacementCost, barcodes })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@library.added:The title and its copies are added.`,
      done: () => {
        resetForm(this.addForm, formDirective, { isbn: '', title: '', author: '', category: '', shelfLocation: '', replacementCost: 0, barcodes: '' });
        this.changed.emit();
      },
    });
  }
}
