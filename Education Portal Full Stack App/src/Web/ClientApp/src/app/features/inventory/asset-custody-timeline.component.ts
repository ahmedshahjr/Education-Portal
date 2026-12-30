import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { formatCalendarDate } from '../../core/i18n/calendar-date.pipe';
import { LocaleService } from '../../core/i18n/locale.service';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { AssetCustodyPeriodDto, InventoryClient } from '../../web-api-client';

/** One custody period as shown in the history table. */
export interface CustodyPeriodRow {
  holderName: string;
  issued: string;
  issueCondition: string;
  returned: string;
  returnCondition: string;
}

/** Every period an asset was held, newest hand-over first, with the dates in the page culture (EDP-68). */
@Component({
  selector: 'app-asset-custody-timeline',
  imports: [DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-custody-timeline.component.html',
})
export class AssetCustodyTimelineComponent implements OnInit {
  private readonly inventory = inject(InventoryClient);
  private readonly locale = inject(LocaleService);

  readonly unitId = input.required<string>();

  protected readonly history = signal<readonly CustodyPeriodRow[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly columns: DataTableColumn<CustodyPeriodRow>[] = [
    { key: 'holder', header: $localize`:@@inventory.history.holder:Held by`, valueFn: (r) => r.holderName, sortable: true },
    { key: 'issued', header: $localize`:@@inventory.history.issued:Handed over`, valueFn: (r) => r.issued, sortable: true },
    { key: 'issueCondition', filter: true, header: $localize`:@@inventory.history.handoverCondition:Condition at handover`, valueFn: (r) => r.issueCondition },
    { key: 'returned', header: $localize`:@@inventory.history.returned:Taken back`, valueFn: (r) => r.returned, sortable: true },
    { key: 'returnCondition', filter: true, header: $localize`:@@inventory.history.returnCondition:Condition at return`, valueFn: (r) => r.returnCondition },
  ];

  ngOnInit(): void {
    this.inventory.getCustodyHistory(this.unitId()).subscribe({
      next: (periods) => this.history.set(periods.map((period) => this.toRow(period))),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  private toRow(period: AssetCustodyPeriodDto): CustodyPeriodRow {
    const culture = this.locale.culture;
    return {
      holderName: period.holderName,
      issued: formatCalendarDate(period.issuedOn, culture),
      issueCondition: period.issueCondition,
      returned: formatCalendarDate(period.returnedOn, culture) || $localize`:@@inventory.history.notReturned:Still with the holder`,
      returnCondition: period.returnCondition ?? '',
    };
  }
}
