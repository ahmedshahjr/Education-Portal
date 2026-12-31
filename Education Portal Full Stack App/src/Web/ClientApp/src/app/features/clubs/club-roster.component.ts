import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ClubMemberDto, ClubsClient, StudentDirectoryItemDto } from '../../web-api-client';
import { AddClubMemberData, AddClubMemberDialog } from './add-club-member.dialog';

/** A club's roster: the students on it, adding one and removing one. */
@Component({
  selector: 'app-club-roster',
  imports: [MatButtonModule, HasRightDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-roster.component.html',
  styleUrl: './club-lists.css',
})
export class ClubRosterComponent {
  private readonly clubs = inject(ClubsClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  readonly clubId = input.required<string>();
  readonly members = input.required<readonly ClubMemberDto[]>();
  /** The students of the club's campus to pick from. */
  readonly students = input.required<readonly StudentDirectoryItemDto[]>();
  readonly changed = output<void>();

  protected readonly moduleSetup = MODULE_CODES.academicSetup;
  protected readonly rightEdit = AccessRight.Edit;

  /** The students who are not on the roster yet; empty until the students have arrived. */
  protected readonly addable = computed(() => {
    const onRoster = new Set(this.members().map((member) => member.studentId));
    return this.students().filter((student) => !onRoster.has(student.id));
  });

  protected add(): void {
    const data: AddClubMemberData = { clubId: this.clubId(), students: this.addable() };
    this.dialog
      .open<AddClubMemberDialog, AddClubMemberData, boolean>(AddClubMemberDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.changed.emit();
        }
      });
  }

  /** Asks first, then takes the student off the roster. */
  protected confirmRemove(member: ClubMemberDto): void {
    this.confirmation
      .ask({
        kind: 'delete',
        title: $localize`:@@clubs.removeMemberTitle:Remove this student from the club?`,
        item: member.name,
        message: $localize`:@@clubs.removeMemberMessage:The student leaves the roster and the place becomes free.`,
        confirmLabel: $localize`:@@clubs.remove:Remove`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.removeMember(member.studentId);
        }
      });
  }

  private removeMember(studentId: string): void {
    this.clubs.removeMember(undefined, this.clubId(), studentId).subscribe({
      next: () => this.changed.emit(),
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }
}
