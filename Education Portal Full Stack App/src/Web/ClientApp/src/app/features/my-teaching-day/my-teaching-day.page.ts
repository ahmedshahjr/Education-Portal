import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { AccessRight, ClassLevel, ExamTermDto, ExamTermsClient, HomeroomsClient, LeaveBalanceDto, LeaveClient, LeaveType, MarkSheetSummaryDto, MarkSheetStatus, MyHomeroomSectionDto, TeacherPortalClient } from '../../web-api-client';
import { fromPickerDate, toPickerDate } from '../../shared/date/picker-date';
import { RightsService } from '../../core/rights/rights.service';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { DayLessonsComponent } from './day-lessons.component';
import { classLevelLabel } from '../school-page/school-page.labels';
import { HomeroomLeaveComponent } from './homeroom-leave/homeroom-leave.component';
import { MySelfServiceComponent } from './my-self-service.component';
import { MyHomeworkQueueComponent } from './my-homework-queue.component';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { MyDailyRegisterRow, MyTeachingDayApi } from './my-teaching-day.api';
import { leaveTypeLabel } from '../../shared/labels/hr-labels';

/**
 * The teacher's own day (EDP-18): today's lessons, in time order. The server limits the list to the signed-in teacher's
 * courses, so the page only shows what it is given.
 */
@Component({
  selector: 'app-my-teaching-day-page',
  imports: [MatTableModule, MatButtonModule, MatCardModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, RouterLink, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent, DayLessonsComponent, MySelfServiceComponent, MyHomeworkQueueComponent, CampusFilterComponent, HomeroomLeaveComponent],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-teaching-day.page.html',
  styleUrl: './my-teaching-day.page.css',
})
export class MyTeachingDayPage {
  private readonly api = inject(MyTeachingDayApi);

  /** The lessons of today, shown by the lessons list. */
  /** The day shown by the lessons list (EDP-18 filter). Starts on today's local date. */
  protected readonly day = signal(dateKey(new Date()));
  protected readonly toPickerDate = toPickerDate;

  /** Shows another day. A cleared or unreadable date keeps the day already shown. */
  protected chooseDay(date: Date | null): void {
    if (date) {
      this.day.set(fromPickerDate(date));
    }
  }

  /** The campus the lessons are filtered to, or null for every campus. */
  protected readonly campusId = signal<string | null>(null);
  /** The teacher's own campuses, for the campus filter (shown only when there is more than one). */
  protected readonly campusOptions = signal<readonly CampusOption[]>([]);
  private readonly teacherPortal = inject(TeacherPortalClient);

  /** The lessons of the chosen day and campus. The server limits them to the teacher's own courses. */
  protected readonly loadLessons = () =>
    this.api.listLessons(this.day()).pipe(
      map((rows) => (this.campusId() ? rows.filter((row) => row.campusId === this.campusId()) : rows))
    );

  /** The key that makes the lessons list load again when the day or the campus changes. */
  protected readonly lessonsKey = computed(() => `${this.day()}|${this.campusId() ?? ''}`);

  private readonly modules = inject(ModulesService);
  /** Whether the school has the Exams module, so the mark sheets section is shown. */
  protected readonly examsOn = this.modules.isEnabled(MODULE_CODES.exams);

  /** Whether a mark sheet row can open its entry grid: the Exams module is on and the teacher may view exams. */
  protected readonly canOpenSheets = this.examsOn && inject(RightsService).can(MODULE_CODES.exams, AccessRight.View);
  protected readonly sheets = signal<readonly MarkSheetSummaryDto[] | null>(null);
  protected readonly sheetsError = signal<string | null>(null);
  /** The exam term the mark sheets are filtered by; null lists every term (EDP-63). */
  protected readonly examTermId = signal<string | null>(null);
  protected readonly examTermOptions = signal<readonly ExamTermDto[]>([]);
  private readonly examTerms = inject(ExamTermsClient);

  /** Whether the school has the Attendance module, so the registers section is shown. */
  protected readonly attendanceOn = this.modules.isEnabled(MODULE_CODES.attendance);
  protected readonly registers = signal<readonly MyDailyRegisterRow[] | null>(null);
  protected readonly registersError = signal<string | null>(null);

  private readonly homeroomClient = inject(HomeroomsClient);
  /** The homeroom sections the teacher is the homeroom teacher of (the Attendance module). */
  protected readonly homerooms = signal<readonly MyHomeroomSectionDto[] | null>(null);
  protected readonly levelLabel = (level: string) => classLevelLabel(level as ClassLevel);
  protected readonly homeroomsError = signal<string | null>(null);

  /** Whether the school has the HR and payroll module, so the self-service leave balance is shown. */
  protected readonly hrOn = this.modules.isEnabled(MODULE_CODES.hrPayroll);

  /** Whether the school has the LMS module, so the homework queue is shown (EDP-18). */
  protected readonly lmsOn = this.modules.isEnabled(MODULE_CODES.lms);
  private readonly leave = inject(LeaveClient);
  /** The signed-in teacher's own leave balance for the current year (EDP-63, Self-Service). */
  protected readonly balance = signal<readonly LeaveBalanceDto[] | null>(null);
  protected readonly balanceError = signal<string | null>(null);

  constructor() {
    this.loadCampusOptions();
    if (this.examsOn) {
      this.loadExamTerms();
      this.loadSheets();
    }
    if (this.attendanceOn) {
      this.loadRegisters();
      this.loadHomerooms();
    }
    if (this.hrOn) {
      this.loadBalance();
    }
  }

  protected loadCampusOptions(): void {
    this.teacherPortal.getMyCampuses().subscribe({
      next: (rows) => this.campusOptions.set(rows.map((row) => ({ id: row.id, name: row.name }))),
      error: () => this.campusOptions.set([]),
    });
  }

  protected loadBalance(): void {
    this.balanceError.set(null);
    this.balance.set(null);
    this.leave.getMyBalance(new Date().getFullYear()).subscribe({
      next: (rows) => this.balance.set(rows),
      error: (error: unknown) => this.balanceError.set(problemMessages(error)[0]),
    });
  }

  /** The leave type's name, with the same translations as the HR leave page. */
  protected typeLabel(type: LeaveType): string {
    return leaveTypeLabel(type);
  }

  protected loadHomerooms(): void {
    this.homeroomsError.set(null);
    this.homerooms.set(null);
    this.homeroomClient.getMine().subscribe({
      next: (rows) => this.homerooms.set(rows),
      error: (error: unknown) => this.homeroomsError.set(problemMessages(error)[0]),
    });
  }
  

  protected loadRegisters(): void {
    this.registersError.set(null);
    this.registers.set(null);
    this.api.listRegisters().subscribe({
      next: (rows) => this.registers.set(rows),
      error: (error: unknown) => this.registersError.set(problemMessages(error)[0]),
    });
  }

  /** The state of a section's register for today, as the teacher reads it. */
  protected registerLabel(row: MyDailyRegisterRow): string {
    if (row.locked) {
      return $localize`:@@myTeachingDay.registerLocked:Locked`;
    }
    return row.saved
      ? $localize`:@@myTeachingDay.registerSaved:Saved`
      : $localize`:@@myTeachingDay.registerNotTaken:Not taken yet`;
  }

  protected loadSheets(): void {
    this.sheetsError.set(null);
    this.sheets.set(null);
    this.api.listMarkSheets(this.examTermId()).subscribe({
      next: (rows) => this.sheets.set(rows),
      error: (error: unknown) => this.sheetsError.set(problemMessages(error)[0]),
    });
  }

  /** The exam terms for the term filter. If they cannot be loaded the filter stays hidden and the sheets still list. */
  protected loadExamTerms(): void {
    this.examTerms.getExamTerms(undefined).subscribe({
      next: (terms) => this.examTermOptions.set(terms),
      error: () => this.examTermOptions.set([]),
    });
  }

  /** Lists the mark sheets of one exam term, or of every term when the choice is cleared. */
  protected chooseExamTerm(value: string): void {
    this.examTermId.set(value || null);
    this.loadSheets();
  }

  /** The paper's day as yyyy-MM-dd, read as a date without a time. */
  protected paperDay(sheet: MarkSheetSummaryDto): string {
    return sheet.paperDate ? dateKey(fromApiDate(sheet.paperDate)) : '';
  }

  /** The state of a mark sheet, as the teacher reads it. */
  protected statusLabel(status: MarkSheetStatus): string {
    switch (status) {
      case MarkSheetStatus.Draft:
        return $localize`:@@myTeachingDay.sheetDraft:Draft`;
      case MarkSheetStatus.Submitted:
        return $localize`:@@myTeachingDay.sheetSubmitted:Submitted`;
      case MarkSheetStatus.ReturnedForCorrection:
        return $localize`:@@myTeachingDay.sheetReturned:Returned`;
      case MarkSheetStatus.Approved:
        return $localize`:@@myTeachingDay.sheetApproved:Approved`;
    }
  }
}
