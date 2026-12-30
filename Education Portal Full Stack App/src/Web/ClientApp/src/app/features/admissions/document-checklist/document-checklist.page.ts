import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { ToastService } from '../../../shared/services/toast.service';
import { AccessRight, CreateSchoolDocumentCommand, SchoolDocumentDto, SchoolDocumentsClient } from '../../../web-api-client';

/** The server's limit on a document name (SchoolDocument.NameMaxLength). */
export const DOCUMENT_NAME_MAX_LENGTH = 100;

/** The school's checklist of documents an admission needs (EDP-29): the list, and the form that adds to it. */
@Component({
  selector: 'app-document-checklist-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    DataTableComponent,
    PageHeaderComponent,
  ],
  templateUrl: './document-checklist.page.html',
  styleUrl: '../admissions.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentChecklistPage implements OnInit {
  private readonly client = inject(SchoolDocumentsClient);
  private readonly toast = inject(ToastService);
  private readonly rights = inject(RightsService);

  protected readonly nameMax = DOCUMENT_NAME_MAX_LENGTH;
  protected readonly documents = signal<readonly SchoolDocumentDto[] | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly busy = signal(false);
  protected readonly canAdd = computed(() => this.rights.can(MODULE_CODES.admissions, AccessRight.Create));

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(DOCUMENT_NAME_MAX_LENGTH)]],
    isCritical: [false],
  });

  protected readonly columns: DataTableColumn<SchoolDocumentDto>[] = [
    { key: 'name', header: $localize`:@@documentChecklist.colName:Document`, valueFn: (d) => d.name },
    {
      key: 'critical', filter: true,
      header: $localize`:@@documentChecklist.colCritical:When it is missing`,
      valueFn: (d) =>
        d.isCritical
          ? $localize`:@@documentChecklist.blocks:The child cannot be enrolled`
          : $localize`:@@documentChecklist.provisional:The child is enrolled as provisional`,
    },
  ];

  ngOnInit(): void {
    this.load();
  }

  protected add(formDirective: FormGroupDirective): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client.create(new CreateSchoolDocumentCommand({ name: value.name.trim(), isCritical: value.isCritical })).subscribe({
      next: () => {
        this.busy.set(false);
        // Resetting the directive too clears the "submitted" state, so the empty form shows no errors.
        formDirective.resetForm({ name: '', isCritical: false });
        this.toast.success($localize`:@@documentChecklist.saved:Document added to the checklist.`);
        this.load();
      },
      error: (problem: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(problem));
      },
    });
  }

  private load(): void {
    this.client.getAll().subscribe({
      next: (list) => this.documents.set(list),
      error: (problem: unknown) => {
        this.documents.set([]);
        this.errors.set(problemMessages(problem));
      },
    });
  }
}
