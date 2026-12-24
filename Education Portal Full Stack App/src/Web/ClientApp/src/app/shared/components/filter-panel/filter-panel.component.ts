import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

/** One tab of a filter: its value and the text shown for it. */
export interface FilterOption<T extends string = string> {
  readonly id: T;
  readonly label: string;
}

/** The pill tabs that filter a list ("All / SaaS / Mobile"), from the theme's filter panel. */
@Component({
  selector: 'app-filter-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './filter-panel.component.html',
})
export class FilterPanelComponent<T extends string = string> {
  readonly options = input.required<readonly FilterOption<T>[]>();
  readonly selected = model.required<T>();
  readonly ariaLabel = input<string>('Filter options');
}
