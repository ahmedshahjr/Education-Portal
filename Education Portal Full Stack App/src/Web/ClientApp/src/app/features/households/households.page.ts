import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, TemplateRef, untracked, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { problemMessages } from '../../core/http/problem-details';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AccessRight, HouseholdListItemDto, HouseholdsClient } from '../../web-api-client';
import { NewHouseholdDialog } from './new-household.dialog';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/** A row of the households table. */
interface HouseholdRow {
  readonly id: string;
  readonly code: string;
  readonly guardian: string;
  readonly phone: string;
  readonly students: number;
  readonly campuses: string;
}

/**
 * The school's households (Students module, EDP-31). Staff find a family by its code, a guardian's name or phone, and open
 * the household to see its guardians and their authority. The server decides what the user may see.
 */
@Component({
  selector: 'app-households-page',
  imports: [MatButtonModule, MatCardModule, MatCheckboxModule, DataTableComponent, PageHeaderComponent,
    CreateFabComponent,
    FilterBarComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './households.page.html',
  styleUrl: './households.css',
})
export class HouseholdsPage {
  protected readonly fabModule = MODULE_CODES.students;
  private readonly client = inject(HouseholdsClient);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly canCreate = computed(() => this.rights.can(MODULE_CODES.students, AccessRight.Create));
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly households = signal<readonly HouseholdListItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly multiSiblingsOnly = signal(false);
  /** The search goes to the server, which also matches a linked student's name (the rows show only the code and guardian). */
  protected readonly search = signal('');
  protected readonly searchPlaceholder = $localize`:@@households.searchPlaceholder:Search by code, guardian, phone or student name...`;

  protected readonly rows = computed<readonly HouseholdRow[]>(() =>
    this.households().map((h) => ({
      id: h.id,
      code: h.code,
      guardian: h.primaryGuardianName ?? '',
      phone: h.primaryGuardianPhone ?? '',
      students: h.linkedStudentsCount,
      campuses: h.campuses.join(', '),
    })),
  );

  private readonly actionsCell = viewChild.required<TemplateRef<{ $implicit: HouseholdRow }>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<HouseholdRow>[]>(() => [
    { key: 'code', header: $localize`:@@households.colCode:Household code`, valueFn: (r) => r.code },
    { key: 'guardian', header: $localize`:@@households.colGuardian:Primary guardian`, valueFn: (r) => r.guardian },
    { key: 'phone', header: $localize`:@@households.colPhone:Phone`, valueFn: (r) => r.phone },
    { key: 'students', header: $localize`:@@households.colStudents:Students`, valueFn: (r) => String(r.students) },
    { key: 'campuses', header: $localize`:@@households.colCampuses:Campuses`, sortable: false, valueFn: (r) => r.campuses },
    { key: 'actions', header: $localize`:@@households.colActions:Actions`, sortable: false, valueFn: () => '', cell: this.actionsCell() },
  ]);

  constructor() {
    // Reload whenever the staff member picks another campus; the server still checks the campus on every request.
    effect(() => {
      this.campusScope.selectedId();
      untracked(() => this.load(this.search().trim() || undefined));
    });
  }

  onSearch(value: string): void {
    this.search.set(value);
    this.load(value.trim() || undefined);
  }

  toggleMultiSiblings(checked: boolean): void {
    this.multiSiblingsOnly.set(checked);
    this.load(this.search().trim() || undefined);
  }

  protected load(search?: string): void {
    this.loadError.set(null);
    this.client.getHouseholds(search, this.multiSiblingsOnly() || undefined, this.campusScope.selectedId() || undefined).subscribe({
      next: (list) => this.households.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  /** Creates a household, then opens it to add its students. */
  protected create(): void {
    this.dialog.open<NewHouseholdDialog, undefined, string>(NewHouseholdDialog, FORM_DIALOG).afterClosed().subscribe((id) => {
      if (id) {
        void this.router.navigate(['/households', id]);
      }
    });
  }

  protected open(row: HouseholdRow): void {
    void this.router.navigate(['/households', row.id]);
  }
}
