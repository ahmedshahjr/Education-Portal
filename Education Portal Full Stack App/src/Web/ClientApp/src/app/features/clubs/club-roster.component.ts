import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { AddClubMemberCommand, ClubMemberDto, ClubsClient, StudentDirectoryItemDto } from '../../web-api-client';

/** A club's roster: the students on it, adding one and removing one. */
@Component({
  selector: 'app-club-roster',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-roster.component.html',
  styleUrl: './club-forms.css',
})
export class ClubRosterComponent {
  private readonly clubs = inject(ClubsClient);
  private readonly toast = inject(ToastService);

  readonly clubId = input.required<string>();
  readonly members = input.required<readonly ClubMemberDto[]>();
  /** The students of the club's campus to pick from. */
  readonly students = input.required<readonly StudentDirectoryItemDto[]>();
  readonly changed = output<void>();

  protected readonly memberForm = inject(FormBuilder).group({
    studentId: [null as string | null, Validators.required],
  });

  protected addMember(): void {
    if (this.memberForm.invalid) {
      this.memberForm.markAllAsTouched();
      return;
    }
    const command = new AddClubMemberCommand({ studentId: this.memberForm.controls.studentId.value! });
    this.clubs.addMember(undefined, this.clubId(), command).subscribe({
      next: () => {
        this.memberForm.reset({ studentId: null });
        this.changed.emit();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  protected removeMember(studentId: string): void {
    this.clubs.removeMember(undefined, this.clubId(), studentId).subscribe({
      next: () => this.changed.emit(),
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }
}
