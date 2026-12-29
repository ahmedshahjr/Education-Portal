import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { problemMessages } from '../../core/http/problem-details';
import { requestedCampusId } from '../../shared/components/campus-filter/requested-campus';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  AdmissionEnquiryDto,
  AdmissionsClient,
  EnquiryOfficerDto,
  EnquiryStatus,
  ProvisionalEnrolmentDto,
  ProvisionalEnrolmentsClient,
} from '../../web-api-client';
import { CloseEnquiryComponent } from './close-enquiry.component';
import { EnquiryFilters } from './enquiry-filters';
import { EnquiryFiltersComponent } from './enquiry-filters.component';
import { EnquiryTableComponent } from './enquiry-table.component';
import { EnrolEnquiryComponent } from './enrol-enquiry.component';
import { ProvisionalChildrenComponent } from './provisional-children.component';
import { RecordEnquiryComponent } from './record-enquiry.component';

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
    RecordEnquiryComponent,
    EnrolEnquiryComponent,
    CloseEnquiryComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './admissions.page.html',
  styleUrl: './admissions.css',
})
export class AdmissionsPage implements OnInit {
  private readonly client = inject(AdmissionsClient);
  private readonly provisionalClient = inject(ProvisionalEnrolmentsClient);
  protected readonly campusScope = inject(CampusScopeService);

  protected readonly enquiries = signal<readonly AdmissionEnquiryDto[]>([]);
  /** Enquiries that can still be approved: not yet enrolled, rejected or closed (EDP-28). */
  protected readonly openEnquiries = computed(() =>
    this.enquiries().filter(
      (e) => e.status !== EnquiryStatus.Enrolled && e.status !== EnquiryStatus.Closed && e.status !== EnquiryStatus.Rejected,
    ),
  );
  /** The staff the officer filter offers: those assigned to a campus the user may view (EDP-28). */
  protected readonly officers = signal<readonly EnquiryOfficerDto[]>([]);
  /** The children admitted provisionally on the selected campus (EDP-29). */
  protected readonly provisional = signal<readonly ProvisionalEnrolmentDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly adding = signal(false);
  protected readonly enrolling = signal(false);
  protected readonly rejecting = signal(false);
  private filters: EnquiryFilters = {};
  private readonly linkedCampusId = requestedCampusId();

  ngOnInit(): void {
    if (this.linkedCampusId) {
      this.campusScope.select(this.linkedCampusId);
    }
    this.loadOfficers();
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

  /** A user who may not view any campus gets an empty list; the enquiries themselves still load. */
  private loadOfficers(): void {
    this.client.getOfficers(undefined).subscribe({
      next: (list) => this.officers.set(list),
      error: () => this.officers.set([]),
    });
  }

  protected applyFilters(filters: EnquiryFilters): void {
    this.filters = filters;
    this.loadEnquiries();
  }

  /** Loads the enquiries the filters choose. An empty filter is not sent. */
  private loadEnquiries(): void {
    const { level, status, channel, officer, from, to } = this.filters;
    this.client.getEnquiries(undefined, undefined, level, status, channel, officer, from, to).subscribe({
      next: (list) => this.enquiries.set(list),
      error: (err) => this.loadError.set(problemMessages(err)[0] ?? ''),
    });
  }

  protected startAdd(): void {
    this.adding.set(true);
  }

  protected startEnrol(): void {
    this.adding.set(false);
    this.enrolling.set(true);
  }

  protected startReject(): void {
    this.adding.set(false);
    this.enrolling.set(false);
    this.rejecting.set(true);
  }

  protected recorded(): void {
    this.adding.set(false);
    this.load();
  }

  protected enrolled(): void {
    this.enrolling.set(false);
    this.load();
  }

  protected closed(): void {
    this.rejecting.set(false);
    this.load();
  }

  /** Closes whichever of the two panels (approve and enrol, or close an enquiry) is open. */
  protected cancelPanel(): void {
    this.enrolling.set(false);
    this.rejecting.set(false);
  }
}
