import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogRef } from '@angular/material/dialog';
import { filter, merge } from 'rxjs';
import { BreadcrumbItem } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';
import { ConfirmationService } from '../confirm-dialog/confirmation.service';
import { PageHeaderComponent } from '../page-header/page-header.component';
import { shownErrorCount } from './form-checks';

/**
 * The frame of every add or edit form (ADR-024). When routed directly (deep link), it renders a full page with breadcrumbs
 * and a sticky Save bar. When opened inside a `MatDialog` (e.g. via `FORM_DIALOG` or `SIDE_DRAWER_DIALOG`), it switches
 * automatically to a dialog/drawer frame with a close button, Escape/backdrop unsaved-changes guard, and sticky footer.
 */
@Component({
  selector: 'app-form-page',
  imports: [NgTemplateOutlet, MatButtonModule, AppIconComponent, PageHeaderComponent],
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

  private readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef, { optional: true });
  private readonly confirmation = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);
  private asking = false;

  /** True when the form page is hosted inside a Material dialog or side drawer instead of a routed page. */
  protected readonly isDialog = this.dialogRef !== null;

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

    if (this.dialogRef) {
      merge(
        this.dialogRef.backdropClick(),
        this.dialogRef.keydownEvents().pipe(filter((event) => event.key === 'Escape'))
      )
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => this.requestClose());
    }
  }

  /** Handles Cancel / Close clicks: in dialog mode, protects unsaved changes before closing or emitting `cancelled`. */
  protected requestClose(): void {
    if (!this.dialogRef) {
      this.cancelled.emit();
      return;
    }
    if (this.busy() || this.asking) {
      return;
    }
    if (!this.form().dirty) {
      this.cancelled.emit();
      return;
    }
    this.asking = true;
    this.confirmation.askToLeave().subscribe((leave) => {
      this.asking = false;
      if (leave) {
        this.cancelled.emit();
      }
    });
  }
}
