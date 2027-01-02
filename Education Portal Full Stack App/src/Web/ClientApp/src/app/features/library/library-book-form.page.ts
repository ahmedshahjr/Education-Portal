import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { AddLibraryBookCommand, CampusesClient, LibraryClient } from '../../web-api-client';
import {
  AUTHOR_MAX_LENGTH,
  barcodesValidator,
  CATEGORY_MAX_LENGTH,
  ISBN_MAX_LENGTH,
  parseBarcodes,
  requiredText,
  SHELF_MAX_LENGTH,
  TITLE_MAX_LENGTH,
} from './library.logic';

/** Adds a title with its copies to the catalogue of a campus (EDP-67). */
@Component({
  selector: 'app-library-book-form-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-book-form.page.html',
})
export class LibraryBookFormPage implements HasUnsavedChanges {
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<LibraryBookFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly dialogData = inject<{ campusId?: string | null } | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@library.breadcrumb:Library`, route: '/library' },
    { label: $localize`:@@library.addHeading:Add a title` },
  ];
  protected readonly limits = { isbn: ISBN_MAX_LENGTH, title: TITLE_MAX_LENGTH, author: AUTHOR_MAX_LENGTH, category: CATEGORY_MAX_LENGTH, shelf: SHELF_MAX_LENGTH };
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', Validators.required],
    title: ['', requiredText(TITLE_MAX_LENGTH)],
    author: ['', requiredText(AUTHOR_MAX_LENGTH)],
    category: ['', requiredText(CATEGORY_MAX_LENGTH)],
    isbn: ['', Validators.maxLength(ISBN_MAX_LENGTH)],
    shelfLocation: ['', Validators.maxLength(SHELF_MAX_LENGTH)],
    replacementCost: [0 as number | null, [Validators.required, Validators.min(0)]],
    barcodes: ['', barcodesValidator],
  });

  constructor() {
    const requested = this.dialogData?.campusId ?? inject(ActivatedRoute, { optional: true })?.snapshot.queryParamMap.get('campusId') ?? null;
    loadCampusOptions(inject(CampusesClient), this.campuses, (id) => this.form.controls.campusId.setValue(id), requested);
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/library'], { queryParams: { campusId: this.form.controls.campusId.value || null } });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new AddLibraryBookCommand({
      campusId: value.campusId,
      title: value.title.trim(),
      author: value.author.trim(),
      category: value.category.trim(),
      isbn: value.isbn.trim() || undefined,
      shelfLocation: value.shelfLocation.trim() || undefined,
      replacementCost: value.replacementCost ?? 0,
      barcodes: parseBarcodes(value.barcodes),
    });
    this.busy.set(true);
    this.errors.set([]);
    this.library.addBook(command).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@library.added:The title and its copies are added.`);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }
}
