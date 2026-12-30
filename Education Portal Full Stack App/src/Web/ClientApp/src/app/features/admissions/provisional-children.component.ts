import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { ProvisionalEnrolmentDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';

/** The children admitted provisionally, with the date by which their documents must arrive (EDP-29). */
@Component({
  selector: 'app-provisional-children',
  imports: [DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './provisional-children.component.html',
  styleUrl: './admissions.css',
})
export class ProvisionalChildrenComponent {
  readonly children = input.required<readonly ProvisionalEnrolmentDto[]>();

  protected readonly columns: DataTableColumn<ProvisionalEnrolmentDto>[] = [
    { key: 'child', header: $localize`:@@admissions.provisionalChild:Child`, valueFn: (r) => r.studentName },
    { key: 'class', filter: true, header: $localize`:@@admissions.provisionalClass:Class`, valueFn: (r) => r.academicYear },
    { key: 'due', header: $localize`:@@admissions.provisionalDue:Documents due by`, valueFn: (r) => dateKey(fromApiDate(r.provisionalUntil)) },
    {
      key: 'status', filter: true,
      header: $localize`:@@admissions.provisionalStatus:Status`,
      valueFn: (r) => (r.isOverdue ? $localize`:@@admissions.provisionalOverdue:Overdue` : $localize`:@@admissions.provisionalOpen:Open`),
    },
  ];
}
