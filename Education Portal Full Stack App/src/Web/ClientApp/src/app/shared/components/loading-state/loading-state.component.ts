import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-loading-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './loading-state.component.html',
  styleUrl: './loading-state.component.css',
})
export class LoadingStateComponent {
  readonly rows = input<number>(4);

  protected rowsArray(): number[] {
    return Array.from({ length: this.rows() }, (_, idx) => idx);
  }
}
