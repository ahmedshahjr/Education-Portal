import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { StudentLeavingBlockersDto } from '../../../web-api-client';

/**
 * What blocks a student from leaving the school (EDP-30): library books on loan, school assets held and fees owed. Shown
 * before a withdrawal so the principal sees what must be cleared. The server checks the same rules when the change is sent.
 */
@Component({
  selector: 'app-student-leaving-clearance',
  imports: [DecimalPipe],
  templateUrl: './student-leaving-clearance.component.html',
  styleUrl: './student-leaving-clearance.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentLeavingClearanceComponent {
  /** The blockers, or null while they load. */
  readonly clearance = input<StudentLeavingBlockersDto | null>(null);
  /** A message when the blockers could not be read (for example the user may not approve on the campus). */
  readonly loadError = input<string | null>(null);
}
