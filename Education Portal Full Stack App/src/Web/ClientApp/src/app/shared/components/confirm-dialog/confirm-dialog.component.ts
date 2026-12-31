import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { AppIconName } from '../../models/navigation.models';
import { AppIconComponent } from '../app-icon/app-icon.component';

/**
 * What the step does: `delete` removes a record, `warning` takes something away without deleting it (suspend, revoke),
 * and `question` only asks before a normal action.
 */
export type ConfirmKind = 'delete' | 'warning' | 'question';

const ICONS: Record<ConfirmKind, AppIconName> = { delete: 'trash-2', warning: 'alert-triangle', question: 'help-circle' };

/** What the dialog says. The caller passes translated text; the dialog closes with true when the user confirms. */
export interface ConfirmDialogData {
  readonly kind: ConfirmKind;
  readonly title: string;
  /** The name of the record the step acts on, so the user sees which one it is. */
  readonly item?: string;
  readonly message: string;
  readonly confirmLabel: string;
  /** What the button that changes nothing says; Cancel when left out. */
  readonly cancelLabel?: string;
}

/** The one confirm step of every screen: delete, or a change that takes effect at once. Open it with `ConfirmationService`. */
@Component({
  selector: 'app-confirm-dialog',
  imports: [MatDialogModule, MatButtonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './confirm-dialog.component.html',
  styleUrl: './confirm-dialog.component.css',
})
export class ConfirmDialogComponent {
  protected readonly data = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
  protected readonly icon = ICONS[this.data.kind];
  protected readonly cancelLabel = this.data.cancelLabel ?? $localize`:@@common.cancel:Cancel`;
  protected readonly danger = this.data.kind !== 'question';
}
