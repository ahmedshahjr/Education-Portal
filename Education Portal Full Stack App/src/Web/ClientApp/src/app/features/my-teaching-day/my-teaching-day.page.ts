import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { weekdayLabel } from '../timetable/timetable.logic';
import { MarkSheetSummaryDto, MarkSheetStatus, TimetableSlotDto } from '../../web-api-client';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { MyDailyRegisterRow, MyTeachingDayApi } from './my-teaching-day.api';

/**
 * The teacher's own day (EDP-18): today's lessons, in time order. The server limits the list to the signed-in teacher's
 * courses, so the page only shows what it is given.
 */
@Component({
  selector: 'app-my-teaching-day-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-teaching-day.page.html',
  styleUrl: './my-teaching-day.page.css',
})
export class MyTeachingDayPage {
  private readonly api = inject(MyTeachingDayApi);

  protected readonly lessons = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  private readonly modules = inject(ModulesService);
  /** Whether the school has the Exams module, so the mark sheets section is shown. */
  protected readonly examsOn = this.modules.isEnabled(MODULE_CODES.exams);
  protected readonly sheets = signal<readonly MarkSheetSummaryDto[] | null>(null);
  protected readonly sheetsError = signal<string | null>(null);

  /** Whether the school has the Attendance module, so the registers section is shown. */
  protected readonly attendanceOn = this.modules.isEnabled(MODULE_CODES.attendance);
  protected readonly registers = signal<readonly MyDailyRegisterRow[] | null>(null);
  protected readonly registersError = signal<string | null>(null);

  constructor() {
    this.load();
    if (this.examsOn) {
      this.loadSheets();
    }
    if (this.attendanceOn) {
      this.loadRegisters();
    }
  }

  protected loadRegisters(): void {
    this.registersError.set(null);
    this.registers.set(null);
    this.api.listRegisters().subscribe({
      next: (rows) => this.registers.set(rows),
      error: (error: unknown) => this.registersError.set(problemMessages(error)[0]),
    });
  }

  /** The state of a course's register for today, as the teacher reads it. */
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

  protected load(): void {
    this.loadError.set(null);
    this.lessons.set(null);
    this.api.listLessons(null).subscribe({
      next: (rows) => this.lessons.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected day(lesson: TimetableSlotDto): string {
    return weekdayLabel(lesson.day);
  }

  /** The start or end time as HH:mm, from the server's time of day. */
  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
