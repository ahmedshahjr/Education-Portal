import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { HouseholdListItemDto, HouseholdsClient } from '../../web-api-client';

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
 * the household to see its guardians and their authority. Read only: the server decides what the user may see.
 */
@Component({
  selector: 'app-households-page',
  imports: [MatCardModule, MatCheckboxModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './households.page.html',
  styleUrl: './households.css',
})
export class HouseholdsPage {
  private readonly client = inject(HouseholdsClient);
  private readonly router = inject(Router);
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly households = signal<readonly HouseholdListItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly multiSiblingsOnly = signal(false);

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

  protected readonly columns: DataTableColumn<HouseholdRow>[] = [
    { key: 'code', header: $localize`:@@households.colCode:Household code`, valueFn: (r) => r.code },
    { key: 'guardian', header: $localize`:@@households.colGuardian:Primary guardian`, valueFn: (r) => r.guardian },
    { key: 'phone', header: $localize`:@@households.colPhone:Phone`, valueFn: (r) => r.phone },
    { key: 'students', header: $localize`:@@households.colStudents:Students`, valueFn: (r) => String(r.students) },
    { key: 'campuses', header: $localize`:@@households.colCampuses:Campuses`, sortable: false, valueFn: (r) => r.campuses },
  ];

  constructor() {
    // Reload whenever the staff member picks another campus; the server still checks the campus on every request.
    effect(() => {
      this.campusScope.selectedId();
      untracked(() => this.load());
    });
  }

  toggleMultiSiblings(checked: boolean): void {
    this.multiSiblingsOnly.set(checked);
    this.load();
  }

  protected load(search?: string): void {
    this.loadError.set(null);
    this.client.getHouseholds(search, this.multiSiblingsOnly() || undefined, this.campusScope.selectedId() || undefined).subscribe({
      next: (list) => this.households.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected open(row: HouseholdRow): void {
    void this.router.navigate(['/households', row.id]);
  }
}
