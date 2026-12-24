import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { HomeroomsClient, LeaveBalanceDto, LeaveClient, LeaveType, MarkSheetSummaryDto, MarkSheetStatus, MyHomeroomSectionDto } from '../../web-api-client';
import { DayLessonsComponent } from './day-lessons.component';
import { MySelfServiceComponent } from './my-self-service.component';
import { MyHomeworkQueueComponent } from './my-homework-queue.component';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { MyDailyRegisterRow, MyTeachingDayApi } from './my-teaching-day.api';

/**
 * The teacher's own day (EDP-18): today's lessons, in time order. The server limits the list to the signed-in teacher's
 * courses, so the page only shows what it is given.
 */
@Component({
  selector: 'app-my-teaching-day-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent, DayLessonsComponent, MySelfServiceComponent, MyHomeworkQueueComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-teaching-day.page.html',
  styleUrl: './my-teaching-day.page.css',
})
export class MyTeachingDayPage {
  private readonly api = inject(MyTeachingDayApi);

  /** The lessons of today, shown by the lessons list. */
  protected readonly loadLessons = () => this.api.listLessons(null);

  private readonly modules = inject(ModulesService);
  /** Whether the school has the Exams module, so the mark sheets section is shown. */
  protected readonly examsOn = this.modules.isEnabled(MODULE_CODES.exams);
  protected readonly sheets = signal<readonly MarkSheetSummaryDto[] | null>(null);
  protected readonly sheetsError = signal<string | null>(null);

  /** Whether the school has the Attendance module, so the registers section is shown. */
  protected readonly attendanceOn = this.modules.isEnabled(MODULE_CODES.attendance);
  protected readonly registers = signal<readonly MyDailyRegisterRow[] | null>(null);
  protected readonly registersError = signal<string | null>(null);

  private readonly homeroomClient = inject(HomeroomsClient);
  /** The homeroom sections the teacher is the homeroom teacher of (the Attendance module). */
  protected readonly homerooms = signal<readonly MyHomeroomSectionDto[] | null>(null);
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
    if (this.examsOn) {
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
    switch (type) {
      case LeaveType.Annual:
        return $localize`:@@staffLeave.type.annual:Annual`;
      case LeaveType.Sick:
        return $localize`:@@staffLeave.type.sick:Sick`;
      case LeaveType.Casual:
        return $localize`:@@staffLeave.type.casual:Casual`;
      case LeaveType.Parental:
        return $localize`:@@staffLeave.type.parental:Parental`;
      case LeaveType.Unpaid:
        return $localize`:@@staffLeave.type.unpaid:Unpaid`;
    }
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
    this.api.listMarkSheets().subscribe({
      next: (rows) => this.sheets.set(rows),
      error: (error: unknown) => this.sheetsError.set(problemMessages(error)[0]),
    });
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
