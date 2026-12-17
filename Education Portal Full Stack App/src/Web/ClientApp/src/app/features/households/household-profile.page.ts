import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { HouseholdGuardianDto, HouseholdProfileDto, HouseholdSiblingDto, HouseholdsClient } from '../../web-api-client';

/**
 * One household's profile (Students module, EDP-31): each guardian's link to each student with the four authority flags, and
 * the students. Read only.
 */
@Component({
  selector: 'app-household-profile-page',
  imports: [MatCardModule, DataTableComponent, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './household-profile.page.html',
  styleUrl: './households.css',
})
export class HouseholdProfilePage implements OnInit {
  private readonly client = inject(HouseholdsClient);

  /** The household's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly profile = signal<HouseholdProfileDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly guardianColumns: DataTableColumn<HouseholdGuardianDto>[] = [
    { key: 'guardianName', header: $localize`:@@households.gColGuardian:Guardian`, valueFn: (g) => g.guardianName },
    { key: 'studentName', header: $localize`:@@households.gColStudent:Student`, valueFn: (g) => g.studentName },
    { key: 'custody', header: $localize`:@@households.gColCustody:Legal custody`, sortable: false, valueFn: (g) => this.yesNo(g.hasLegalCustody) },
    { key: 'pickup', header: $localize`:@@households.gColPickup:Can collect`, sortable: false, valueFn: (g) => this.yesNo(g.canCollectStudent) },
    { key: 'academic', header: $localize`:@@households.gColAcademic:Academic notices`, sortable: false, valueFn: (g) => this.yesNo(g.receivesAcademicNotices) },
    { key: 'financial', header: $localize`:@@households.gColFinancial:Financial notices`, sortable: false, valueFn: (g) => this.yesNo(g.receivesFinancialNotices) },
  ];

  protected readonly siblingColumns: DataTableColumn<HouseholdSiblingDto>[] = [
    { key: 'name', header: $localize`:@@households.sColName:Name`, valueFn: (s) => `${s.firstName} ${s.lastName}` },
    { key: 'classApplied', header: $localize`:@@households.sColClass:Class applied`, valueFn: (s) => s.classApplied },
  ];

  ngOnInit(): void {
    this.client.getHouseholdProfile(this.id()).subscribe({
      next: (p) => this.profile.set(p),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  private yesNo(value: boolean): string {
    return value ? $localize`:@@households.yes:Yes` : $localize`:@@households.no:No`;
  }
}
