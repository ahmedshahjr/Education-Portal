import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { AccessRight, GradingScaleDto, GradingScalesClient, ModuleCode } from '../../web-api-client';
import { describeBands } from './exams.logic';

/** A grading scale as the table shows it: its name and its bands in one line. */
interface ScaleRow {
  readonly id: string;
  readonly name: string;
  readonly bands: string;
}

/** The grading scales of the school: each is a list of bands (a range of percent, a letter and grade points). */
@Component({
  selector: 'app-grading-scales-panel',
  imports: [RouterLink, MatButtonModule, MatCardModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './grading-scales-panel.component.html',
  styleUrl: '../academics/academics.css',
})
export class GradingScalesPanelComponent implements OnInit {
  private readonly client = inject(GradingScalesClient);
  private readonly rights = inject(RightsService);

  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.Exams, AccessRight.Create));

  protected readonly scales = signal<readonly GradingScaleDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly rows = computed<readonly ScaleRow[]>(() =>
    (this.scales() ?? []).map((scale) => ({ id: scale.id, name: scale.name, bands: describeBands(scale.bands) }))
  );

  protected readonly columns: DataTableColumn<ScaleRow>[] = [
    { key: 'name', header: $localize`:@@exams.colScale:Grading scale`, valueFn: (s) => s.name },
    { key: 'bands', header: $localize`:@@exams.colBands:Bands`, valueFn: (s) => s.bands },
  ];

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.loadError.set(null);
    this.client.getGradingScales().subscribe({
      next: (scales) => this.scales.set(scales),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
