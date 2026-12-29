import { ChangeDetectionStrategy, Component, input, OnInit, TemplateRef, ViewChild } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { DataTableCellContext, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { AttendanceLockChangeDto } from '../../web-api-client';
import { lockColumns } from './lock-columns';
import { withReasonCell } from './reason-cell';

/** The lock and unlock history of the section, with the unlock reasons (EDP-34). */
@Component({
  selector: 'app-attendance-lock-history',
  imports: [MatCardModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-lock-history.component.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceLockHistoryComponent implements OnInit {
  /** Null while the history loads. */
  readonly changes = input.required<readonly AttendanceLockChangeDto[] | null>();

  @ViewChild('reasonCell', { static: true }) private readonly reasonCell!: TemplateRef<DataTableCellContext<{ reason?: string }>>;

  protected columns = lockColumns();

  ngOnInit(): void {
    this.columns = withReasonCell(this.columns, this.reasonCell);
  }
}
