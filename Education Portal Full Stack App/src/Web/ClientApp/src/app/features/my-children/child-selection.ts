import { computed, inject, Injectable, signal } from '@angular/core';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { MyChildSummaryDto, UserDetailsDto } from '../../web-api-client';

/** The parent's linked children, which one is shown, and which tabs that child and the school's modules allow. */
@Injectable()
export class ChildSelection {
  private readonly modules = inject(ModulesService);

  readonly selectedId = signal<string | null>(null);

  readonly children = signal<readonly UserDetailsDto[] | null>(null);
  /** The household header (EDP-65): each linked child's class level and first campus, from the server. */
  readonly summaries = signal<readonly MyChildSummaryDto[] | null>(null);
  readonly selectedSummary = computed(() => this.summaries()?.find((child) => child.id === this.selectedId()) ?? null);
  /** The selected child's notice flags (split custody, EDP-19). Unknown means shown: the server still refuses what the link does not allow. */
  private readonly academicNotices = computed(() => this.selectedSummary()?.receivesAcademicNotices ?? true);
  private readonly financialNotices = computed(() => this.selectedSummary()?.receivesFinancialNotices ?? true);
  /** Leave requests need the module and academic notices. */
  readonly leaveEnabled = computed(() => this.communicationEnabled() && this.academicNotices());
  /** The Fees tab and its request are shown only when the Fees module is on for the school (the server refuses it otherwise, SEC-AUTHZ-01). */
  readonly feesEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.fees) && this.financialNotices());
  /** Each tab and its request is shown only when its module is on for the school (EDP-65, graceful per-tab gating). */
  readonly attendanceEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.attendance) && this.academicNotices());
  readonly resultsEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.exams) && this.academicNotices());
  readonly hostelEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.hostel) && this.academicNotices());
  readonly transportEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.transport) && this.academicNotices());
  readonly timetableEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.timetable) && this.academicNotices());
  readonly homeworkEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.lms) && this.academicNotices());
  readonly communicationEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.parentCommunication));
}
