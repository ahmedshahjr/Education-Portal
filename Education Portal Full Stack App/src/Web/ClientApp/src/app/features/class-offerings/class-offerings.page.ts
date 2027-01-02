import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  ClassOfferingsClient,
  IClassOfferingDto,
  ModuleCode,
} from '../../web-api-client';
import { admissionStatusLabel, classLevelLabel } from '../school-page/school-page.labels';
import { rowsForCampus } from './class-offerings.logic';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';

/** A class offering as the table shows it, with its campus name resolved ("All campuses" when it has none). */
interface OfferingRow extends IClassOfferingDto {
  readonly campusName: string;
}

/** How an offering is named to the user: its class and academic year. */
const offeringName = (offering: IClassOfferingDto): string => `${classLevelLabel(offering.level)} ${offering.academicYear}`;

/**
 * The school's class offerings (School module), as a table; they are added and changed on their own page. When the school has
 * more than one campus, a dropdown above the table filters the rows by campus (AC4.1, AC4.2); the server still decides which
 * offerings the user may see and change.
 */
@Component({
  selector: 'app-class-offerings-page',
  imports: [
    MatButtonModule,
    MatCardModule,
    RouterLink,
    PageHeaderComponent,
    EmptyStateComponent,
    DataTableComponent,
    CampusFilterComponent,
    AppIconComponent,
    HasRightDirective,
    CreateFabComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './class-offerings.page.html',
  styleUrl: './class-offerings.page.css',
})
export class ClassOfferingsPage {
  protected readonly fabModule = ModuleCode.School;
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  protected readonly schoolModule = ModuleCode.School;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly rightDelete = AccessRight.Delete;

  protected readonly offerings = signal<readonly OfferingRow[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  /** The campus the list is filtered to, or null for all campuses. */
  protected readonly selectedCampusId = signal<string | null>(requestedCampusId());

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly campusOptions = computed<readonly CampusOption[]>(() =>
    this.campuses().map((campus) => ({ id: campus.id, name: campus.name }))
  );

  protected readonly visibleOfferings = computed(() =>
    rowsForCampus(this.offerings() ?? [], this.selectedCampusId())
  );

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<OfferingRow>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<OfferingRow>[]>(() => [
    { key: 'campus', header: $localize`:@@classOfferings.colCampus:Campus`, valueFn: (o) => o.campusName },
    { key: 'level', filter: true, header: $localize`:@@classOfferings.colLevel:Class`, valueFn: (o) => classLevelLabel(o.level) },
    { key: 'year', filter: true, header: $localize`:@@classOfferings.colYear:Academic year`, valueFn: (o) => o.academicYear },
    { key: 'fee', header: $localize`:@@classOfferings.colFee:Monthly fee`, valueFn: (o) => `${o.currencyCode} ${o.monthlyFee}` },
    { key: 'seats', header: $localize`:@@classOfferings.colSeats:Seats left`, valueFn: (o) => `${o.seatsAvailable} / ${o.seatsTotal}` },
    { key: 'status', filter: true, header: $localize`:@@classOfferings.colStatus:Admissions`, valueFn: (o) => admissionStatusLabel(o.status) },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.offerings.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses);
        this.loadOfferings(campuses);
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  private loadOfferings(campuses: readonly CampusDto[]): void {
    const names = new Map(campuses.map((campus) => [campus.id, campus.name]));
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (rows) =>
        this.offerings.set(
          rows.map((row) => ({
            ...row,
            campusName: row.campusId ? (names.get(row.campusId) ?? '') : $localize`:@@classOfferings.allCampuses:All campuses`,
          }))
        ),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected editAria(offering: IClassOfferingDto): string {
    return $localize`:@@classOfferings.editOf:Edit ${offeringName(offering)}:name:`;
  }

  protected deleteAria(offering: IClassOfferingDto): string {
    return $localize`:@@classOfferings.deleteOf:Delete ${offeringName(offering)}:name:`;
  }

  protected confirmDelete(offering: IClassOfferingDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@classOfferings.deleteTitle:Delete this class offering?`,
      item: offeringName(offering),
      message: $localize`:@@classOfferings.deleteMessage:It is removed from the school's public page.`,
      confirmLabel: $localize`:@@classOfferings.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.delete(offering.id);
      }
    });
  }

  private delete(id: string): void {
    this.busy.set(true);
    this.errors.set([]);
    this.offeringsClient.deleteClassOffering(undefined, id).subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success($localize`:@@classOfferings.deleted:Class offering deleted.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
