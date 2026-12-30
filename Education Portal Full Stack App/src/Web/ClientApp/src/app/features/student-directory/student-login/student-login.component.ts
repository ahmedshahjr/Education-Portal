import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { FORM_DIALOG } from '../../../shared/components/entity-form/form-dialog.component';
import { StudentLoginData, StudentLoginDialog } from './student-login.dialog';

/** Offers to create the student's login, and says what to do with it once it is created (EDP-64). */
@Component({
  selector: 'app-student-login',
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-login.component.html',
})
export class StudentLoginComponent {
  private readonly dialog = inject(MatDialog);

  readonly studentId = input.required<string>();

  protected readonly created = signal(false);

  constructor() {
    effect(() => {
      this.studentId();
      this.created.set(false);
    });
  }

  protected create(): void {
    this.dialog
      .open<StudentLoginDialog, StudentLoginData, boolean>(StudentLoginDialog, { ...FORM_DIALOG, data: { studentId: this.studentId() } })
      .afterClosed()
      .subscribe((created) => {
        if (created) {
          this.created.set(true);
        }
      });
  }
}
