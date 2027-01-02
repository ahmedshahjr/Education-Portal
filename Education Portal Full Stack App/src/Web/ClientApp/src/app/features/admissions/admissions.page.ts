import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  AccessRight,
  AdmissionEnquiryDto,
  AdmissionsClient,
  ProvisionalEnrolmentDto,
  ProvisionalEnrolmentsClient,
} from '../../web-api-client';
import { CloseEnquiryDialog } from './close-enquiry.dialog';
import { EnquiryFilters } from './enquiry-filters';
import { EnquiryFiltersComponent } from './enquiry-filters.component';
import { EnquiryTableComponent } from './enquiry-table.component';
import { ProvisionalChildrenComponent } from './provisional-children.component';

/**
 * The admission enquiries of the selected campus (Admissions module, T-006.1). Staff record an enquiry taken by phone or in
 * person and see the ones already on the campus. Only the server decides rights; this page hides what the user cannot do.
 */
@Component({
  selector: 'app-admissions-page',
  imports: [
    MatCardModule,
    PageHeaderComponent,
    ProvisionalChildrenComponent,
    EnquiryFiltersComponent,
    EnquiryTableComponent,
    CreateFabComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admissions.page.html',
  styleUrl: './admissions.css',
})
export class AdmissionsPage implements OnInit {
  private readonly client = inject(AdmissionsClient);
  private readonly provisionalClient = inject(ProvisionalEnrolmentsClient);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly admissionsModule = MODULE_CODES.admissions;
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly enquiries = signal<readonly AdmissionEnquiryDto[]>([]);
  /** The children admitted provisionally on the selected campus (EDP-29). */
  protected readonly provisional = signal<readonly ProvisionalEnrolmentDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  /** An enquiry is recorded on the chosen campus, so one must be chosen. The server checks the Create right again. */
  protected readonly canRecord = computed(() => {
    const campusId = this.campusScope.selectedId();
    return !!campusId && this.rights.can(MODULE_CODES.admissions, AccessRight.Create, campusId);
  });
  private filters: EnquiryFilters = {};
  private readonly linkedCampusId = requestedCampusId();

  ngOnInit(): void {
    if (this.linkedCampusId) {
      this.campusScope.select(this.linkedCampusId);
    }
    this.load();
  }

  /** The provisional list of the selected campus. A campus that is not chosen shows none. */
  private loadProvisional(): void {
    const campusId = this.campusScope.selectedId();
    if (!campusId) {
      this.provisional.set([]);
      return;
    }
    this.provisionalClient.getProvisional(campusId).subscribe({
      next: (list) => this.provisional.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.loadProvisional();
    this.loadEnquiries();
  }

  protected applyFilters(filters: EnquiryFilters): void {
    this.filters = filters;
    this.loadEnquiries();
  }

  /** Loads the enquiries of the chosen dates. An empty end is not sent. */
  private loadEnquiries(): void {
    const { from, to } = this.filters;
    this.client.getEnquiries(undefined, undefined, undefined, undefined, undefined, undefined, from, to).subscribe({
      next: (list) => this.enquiries.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected closeEnquiry(enquiry: AdmissionEnquiryDto): void {
    this.dialog
      .open<CloseEnquiryDialog, AdmissionEnquiryDto, boolean>(CloseEnquiryDialog, { ...FORM_DIALOG, data: enquiry })
      .afterClosed()
      .subscribe((closed) => {
        if (closed) {
          this.load();
        }
      });
  }
}
