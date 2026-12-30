import { ChangeDetectionStrategy, Component, input, OnInit, output, TemplateRef, ViewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { UnmarkedSectionDto } from '../../web-api-client';

/** The sections not yet marked on the register's day, each openable (EDP-33). */
@Component({
  selector: 'app-attendance-unmarked-sections',
  imports: [MatButtonModule, MatCardModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './attendance-unmarked-sections.component.html',
  styleUrl: '../academics/academics.css',
})
export class AttendanceUnmarkedSectionsComponent implements OnInit {
  readonly rows = input.required<UnmarkedSectionDto[]>();
  readonly loading = input.required<boolean>();
  readonly sectionLabel = input.required<(sectionId: string, name: string) => string>();

  readonly opened = output<UnmarkedSectionDto>();

  @ViewChild('openUnmarkedAction', { static: true }) private readonly openUnmarkedAction!: TemplateRef<DataTableCellContext<UnmarkedSectionDto>>;

  protected readonly columns: DataTableColumn<UnmarkedSectionDto>[] = [
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (r) => this.sectionLabel()(r.sectionId, r.sectionName) },
    { key: 'campus', filter: true, header: $localize`:@@attendance.colCampus:Campus`, valueFn: (r) => r.campusName },
  ];

  ngOnInit(): void {
    this.columns.push({ key: 'open', header: $localize`:@@attendance.colAction:Action`, sortable: false, cell: this.openUnmarkedAction });
  }
}
