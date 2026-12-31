import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { SchoolSummaryDto } from '../../web-api-client';
import { SchoolProfileDialog } from './school-profile.dialog';

/** Master portal: a school's name and the domain it is reached on. Edit opens them in a dialog. */
@Component({
  selector: 'app-school-profile',
  imports: [MatButtonModule, MatCardModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-profile.component.html',
  styleUrl: './school-profile.component.css',
})
export class SchoolProfileComponent {
  private readonly dialog = inject(MatDialog);

  readonly school = input.required<SchoolSummaryDto>();

  /** Raised with the school as the server now holds it, after a save. */
  readonly saved = output<SchoolSummaryDto>();

  protected edit(): void {
    this.dialog
      .open<SchoolProfileDialog, SchoolSummaryDto, SchoolSummaryDto>(SchoolProfileDialog, { ...FORM_DIALOG, data: this.school() })
      .afterClosed()
      .subscribe((school) => {
        if (school) {
          this.saved.emit(school);
        }
      });
  }
}
