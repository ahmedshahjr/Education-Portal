import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { BreadcrumbItem } from '../../models/navigation.models';
import { PageHeaderComponent } from '../page-header/page-header.component';
import { shownErrorCount } from './form-checks';

/**
 * The frame of every add or edit form that is too large for a dialog (ADR-024): a header with the way back, the sections
 * (`app-form-section`) and a Save bar that stays in view. Put it inside the page's own `<form>`; Save submits that form.
 * Buttons with the attribute `formActions`, such as Delete, go in the header.
 */
@Component({
  selector: 'app-form-page',
  imports: [MatButtonModule, PageHeaderComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './form-page.component.html',
  styleUrl: './form-page.component.css',
})
export class FormPageComponent {
  readonly heading = input.required<string>();
  readonly subtitle = input($localize`:@@form.requiredHint:Fields marked * are required.`);
  readonly breadcrumbs = input<readonly BreadcrumbItem[]>([]);
  readonly form = input.required<AbstractControl>();
  readonly busy = input(false);
  /** The words on the button that sends the form, for a form that does more than save. */
  readonly saveLabel = input($localize`:@@form.save:Save`);
  /** False hides the Save bar, for someone who may only read the values. */
  readonly editable = input(true);
  /** The server's messages, already translated. */
  readonly errors = input<readonly string[]>([]);
  readonly cancelled = output<void>();

  /** Raised on every change of the form, which is not a signal itself. */
  private readonly formChange = signal(0);

  protected readonly note = computed(() => {
    this.formChange();
    const wrong = shownErrorCount(this.form());
    if (wrong > 0) {
      return $localize`:@@form.fieldsNeedAttention:Fields that need attention: ${wrong}:count:`;
    }
    return this.form().dirty ? $localize`:@@form.unsaved:Unsaved changes` : $localize`:@@form.noChanges:No changes yet`;
  });

  constructor() {
    effect((onCleanup) => {
      const changes = this.form().events.subscribe(() => this.formChange.update((n) => n + 1));
      onCleanup(() => changes.unsubscribe());
    });
  }
}
