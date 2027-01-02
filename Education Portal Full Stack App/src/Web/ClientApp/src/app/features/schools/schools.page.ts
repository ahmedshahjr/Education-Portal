import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ToastService } from '../../shared/services/toast.service';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { SIDE_DRAWER_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { SchoolFormPage } from './school-form.page';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import {
  CountriesClient,
  CountryDto,
  SchoolsClient,
  SchoolSummaryDto,
  UpdateSchoolCountryCommand,
} from '../../web-api-client';
import { SchoolPlan, schoolPlan } from './school-plan.logic';

/** How long a search waits after the last key press, in milliseconds (kept for the search box's timing). */
export const SEARCH_DELAY_MS = 300;

/** Every school and country is loaded in one page: the table filters, searches and pages them on the client. */
const ALL_ITEMS = 100;

/**
 * Master portal: every school on the platform, as a table. The country filter and the search narrow it; each row can change its
 * country, open its modules, open its branding, or be deleted. Adding a school has its own page. Master tenant
 * administrators only.
 */
@Component({
  selector: 'app-schools-page',
  imports: [
    MatCardModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    MatTooltipModule,
    PageHeaderComponent,
    EmptyStateComponent,
    AppIconComponent,
    DataTableComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './schools.page.html',
  styleUrl: './schools.page.css',
})
export class SchoolsPage {
  private readonly client = inject(SchoolsClient);
  private readonly countriesClient = inject(CountriesClient);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  protected readonly schools = signal<readonly SchoolSummaryDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  /** The countries to pick from. */
  protected readonly countries = signal<readonly CountryDto[]>([]);
  protected readonly assigning = signal<string | null>(null);

  /** The country the table is limited to, or null for every country. */
  private readonly countryCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolSummaryDto>>>('countryCell');
  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolSummaryDto>>>('nameCell');
  private readonly planCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolSummaryDto>>>('planCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolSummaryDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<SchoolSummaryDto>[]>(() => [
    { key: 'name', header: $localize`:@@schools.school:School`, valueFn: (s) => s.name, cell: this.nameCell() },
    { key: 'domain', header: $localize`:@@schools.domain:Domain`, valueFn: (s) => s.domain },
    { key: 'plan', filter: (s) => this.plan(s)?.kind ?? '', header: $localize`:@@schools.plan:Plan`, valueFn: (s) => this.plan(s)?.label ?? '', cell: this.planCell() },
    { key: 'country', filter: true, header: $localize`:@@schools.country:Country`, valueFn: (s) => this.countryName(s.countryId), cell: this.countryCell(), sortable: false },
    { key: 'pack', filter: true, header: $localize`:@@schools.countryPack:Country pack`, valueFn: (s) => this.pack(s) },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
    this.countriesClient.getCountries(1, ALL_ITEMS).subscribe({
      next: (page) => this.countries.set(page.items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.schools.set(null);
    this.client.getSchools(1, ALL_ITEMS, undefined, undefined).subscribe({
      next: (page) => this.schools.set(page.items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Whether the school is on its free trial or paid, for the Plan column. The master tenant has none. */
  protected plan(school: SchoolSummaryDto): SchoolPlan | null {
    return schoolPlan(school, new Date());
  }

  /** The code and version of the school's country pack, or an empty text before it is bound. */
  protected pack(school: SchoolSummaryDto): string {
    return school.countryPackCode ? `${school.countryPackCode} v${school.countryPackVersion}` : '';
  }

  /** The name of a school's country, for the table's text (the row shows the country picker). */
  protected countryName(countryId: string | null | undefined): string {
    return this.countries().find((c) => c.id === countryId)?.name ?? '';
  }

  /** Adding a school has its own page: `/schools/new`. */
  protected addSchool(): void {
    this.dialog
      .open<SchoolFormPage, void, boolean>(SchoolFormPage, SIDE_DRAWER_DIALOG)
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.load();
        }
      });
  }

  protected assignCountry(school: SchoolSummaryDto, countryId: string | null): void {
    this.assigning.set(school.id);
    this.client.updateSchoolCountry(school.id, new UpdateSchoolCountryCommand({ countryId: countryId ?? undefined })).subscribe({
      next: () => {
        this.assigning.set(null);
        this.toast.success($localize`:@@schools.countrySaved:Country of ${school.name}:SCHOOL: saved`);
        this.load();
      },
      error: (error: unknown) => {
        this.assigning.set(null);
        this.toast.error(error);
        this.load();
      },
    });
  }

  /** Asks first: a deleted school disappears everywhere, but its rows are kept. */
  protected confirmDeleteSchool(school: SchoolSummaryDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@schools.deleteTitle:Delete this school?`,
      item: school.name,
      message: $localize`:@@schools.deleteMessage:The school disappears everywhere: its domain stops working and its subscription stops running. Its data is kept.`,
      confirmLabel: $localize`:@@schools.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.deleteSchool(school);
      }
    });
  }

  private deleteSchool(school: SchoolSummaryDto): void {
    this.client.deleteSchool(school.id).subscribe({
      next: () => {
        this.toast.success($localize`:@@schools.deleted:School deleted.`);
        this.load();
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected planLabel(school: SchoolSummaryDto): string {
    return $localize`:@@schools.planOfSchool:Plan and modules of ${school.name}:SCHOOL:`;
  }

  protected brandingLabel(school: SchoolSummaryDto): string {
    return $localize`:@@schools.brandingOfSchool:Branding of ${school.name}:SCHOOL:`;
  }

  protected deleteLabel(school: SchoolSummaryDto): string {
    return $localize`:@@schools.deleteSchool:Delete ${school.name}:SCHOOL:`;
  }

  protected showModules(school: SchoolSummaryDto): void {
    this.router.navigate(['/schools', school.id]);
  }

  protected edit(school: SchoolSummaryDto): void {
    this.router.navigate(['/schools', school.id, 'branding']);
  }
}
