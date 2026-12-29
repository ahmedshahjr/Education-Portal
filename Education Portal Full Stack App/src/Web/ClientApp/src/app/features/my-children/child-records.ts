import { inject, Injectable, signal } from '@angular/core';
import { problemMessages } from '../../core/http/problem-details';
import {
  ChildHomeworkDto,
  MyChildFeesDto,
  MyChildHostelDto,
  MyChildLeaveRequestDto,
  MyChildTransportDto,
  MySectionAttendanceDto,
  MyTermResultDto,
  ParentsClient,
  TimetableSlotDto,
} from '../../web-api-client';
import { ChildSelection } from './child-selection';

/** What the server holds about the selected child. A reply that arrives after the parent has switched child is ignored. */
@Injectable()
export class ChildRecords {
  private readonly parents = inject(ParentsClient);
  private readonly selection = inject(ChildSelection);

  readonly attendance = signal<readonly MySectionAttendanceDto[] | null>(null);
  readonly attendanceError = signal<string | null>(null);
  readonly homework = signal<readonly ChildHomeworkDto[] | null>(null);
  readonly homeworkError = signal<string | null>(null);
  readonly results = signal<readonly MyTermResultDto[] | null>(null);
  readonly resultsError = signal<string | null>(null);
  readonly timetable = signal<readonly TimetableSlotDto[] | null>(null);
  readonly timetableError = signal<string | null>(null);
  readonly transport = signal<readonly MyChildTransportDto[] | null>(null);
  readonly transportError = signal<string | null>(null);
  readonly hostel = signal<MyChildHostelDto | null>(null);
  readonly hostelError = signal<string | null>(null);
  readonly fees = signal<MyChildFeesDto | null>(null);
  readonly feesError = signal<string | null>(null);
  readonly leaves = signal<readonly MyChildLeaveRequestDto[] | null>(null);
  readonly leavesError = signal<string | null>(null);

  /** Clears the previous child's records and loads those of this child that the tabs show. */
  load(childId: string): void {
    this.attendance.set(null);
    this.attendanceError.set(null);
    this.homework.set(null);
    this.homeworkError.set(null);
    this.results.set(null);
    this.resultsError.set(null);
    this.timetable.set(null);
    this.timetableError.set(null);
    this.transport.set(null);
    this.transportError.set(null);
    this.hostel.set(null);
    this.hostelError.set(null);
    this.fees.set(null);
    this.feesError.set(null);
    this.leaves.set(null);
    this.leavesError.set(null);

    if (this.selection.leaveEnabled()) {
      this.loadLeaves(childId);
    }
    if (this.selection.feesEnabled()) {
      this.parents.getMyChildFees(childId).subscribe({
        next: (fees) => this.ifSelected(childId, () => this.fees.set(fees)),
        error: (error: unknown) => this.ifSelected(childId, () => this.feesError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.attendanceEnabled()) {
      this.parents.getMyChildAttendance(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.attendance.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.attendanceError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.homeworkEnabled()) {
      this.parents.getMyChildHomework(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.homework.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.homeworkError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.resultsEnabled()) {
      this.parents.getMyChildResults(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.results.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.resultsError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.hostelEnabled()) {
      this.parents.getMyChildHostel(childId).subscribe({
        next: (hostel) => this.ifSelected(childId, () => this.hostel.set(hostel)),
        error: (error: unknown) => this.ifSelected(childId, () => this.hostelError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.transportEnabled()) {
      this.parents.getMyChildTransport(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.transport.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.transportError.set(problemMessages(error)[0])),
      });
    }
    if (this.selection.timetableEnabled()) {
      this.parents.getMyChildTimetable(childId, undefined).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.timetable.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.timetableError.set(problemMessages(error)[0])),
      });
    }
  }

  loadLeaves(childId: string): void {
    this.parents.getMyChildLeaveRequests(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.leaves.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.leavesError.set(problemMessages(error)[0])),
    });
  }

  ifSelected(childId: string, apply: () => void): void {
    if (this.selection.selectedId() === childId) {
      apply();
    }
  }
}
