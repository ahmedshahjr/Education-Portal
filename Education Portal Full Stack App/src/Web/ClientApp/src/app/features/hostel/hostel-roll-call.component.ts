import { ChangeDetectionStrategy, Component, effect, inject, input, signal, computed } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { ToastService } from '../../shared/services/toast.service';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { HostelClient, HostelRollCallRowDto, HostelStudentRollCallDto, RecordHostelRollCallCommand, RollCallMark } from '../../web-api-client';

/**
 * Tonight's roll call of a room (EDP-72): one row per open bed, with a present or absent mark. The server records the day's marks
 * once and refuses a second roll call on the same day; this screen shows the marks already recorded and disables the button then.
 */
@Component({
  selector: 'app-hostel-roll-call',
  imports: [CalendarDatePipe, MatButtonModule, MatCardModule, MatCheckboxModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hostel-roll-call.component.html',
  styleUrl: './hostel-roll-call.component.css',
})
export class HostelRollCallComponent {
  private readonly hostel = inject(HostelClient);
  private readonly toast = inject(ToastService);

  /** The room whose roll call is shown. */
  readonly roomId = input.required<string>();

  readonly rows = signal<readonly HostelRollCallRowDto[]>([]);
  /** The mark the user has chosen per bed, true for present. Starts present for every bed. */
  readonly marks = signal<Record<string, boolean>>({});
  readonly saving = signal(false);
  /** The boarder whose past marks are open, or null. */
  readonly history = signal<{ readonly studentId: string; readonly studentName: string; readonly nights: readonly HostelStudentRollCallDto[] } | null>(null);

  /** True once today's roll call has been recorded for every bed of the room. */
  readonly recorded = computed(() => this.rows().length > 0 && this.rows().every((row) => row.present !== null && row.present !== undefined));

  constructor() {
    effect(() => {
      this.history.set(null);
      this.load(this.roomId());
    });
  }

  isPresent(allocationId: string): boolean {
    return this.marks()[allocationId] ?? true;
  }

  setPresent(allocationId: string, present: boolean): void {
    this.marks.update((current) => ({ ...current, [allocationId]: present }));
  }

  showHistory(row: HostelRollCallRowDto): void {
    this.hostel.getStudentRollCalls(undefined, row.studentId).subscribe({
      next: (nights) => this.history.set({ studentId: row.studentId, studentName: row.studentName, nights }),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  record(): void {
    const marks = this.rows().map(
      (row) => new RollCallMark({ allocationId: row.allocationId, present: this.isPresent(row.allocationId) }),
    );
    const body = new RecordHostelRollCallCommand({ roomId: this.roomId(), marks });
    this.saving.set(true);
    this.hostel.recordRollCall(undefined, this.roomId(), body).subscribe({
      next: () => {
        this.saving.set(false);
        this.load(this.roomId());
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  private load(roomId: string): void {
    this.hostel.getRollCall(undefined, roomId).subscribe({
      next: (rows) => {
        this.rows.set(rows);
        this.marks.set(Object.fromEntries(rows.map((row) => [row.allocationId, row.present ?? true])));
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
