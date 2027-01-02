import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../../core/http/problem-details';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { ToastService } from '../../../shared/services/toast.service';
import { AccessRight, SchoolDocumentDto, SchoolDocumentsClient } from '../../../web-api-client';
import { DocumentAddDialog } from './document-add.dialog';
import { CreateFabComponent } from '../../../shared/components/create-fab/create-fab.component';

/** The school's checklist of documents an admission needs (EDP-29): the list, and the button that adds to it. */
@Component({
  selector: 'app-document-checklist-page',
  imports: [MatButtonModule, DataTableComponent, PageHeaderComponent,
    CreateFabComponent,],
  templateUrl: './document-checklist.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentChecklistPage implements OnInit {
  protected readonly fabModule = MODULE_CODES.admissions;
  private readonly client = inject(SchoolDocumentsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);

  protected readonly documents = signal<readonly SchoolDocumentDto[] | null>(null);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly canAdd = computed(() => this.rights.can(MODULE_CODES.admissions, AccessRight.Create));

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

  protected add(): void {
    this.dialog
      .open<DocumentAddDialog, void, boolean>(DocumentAddDialog, FORM_DIALOG)
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.toast.success($localize`:@@documentChecklist.saved:Document added to the checklist.`);
          this.load();
        }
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
