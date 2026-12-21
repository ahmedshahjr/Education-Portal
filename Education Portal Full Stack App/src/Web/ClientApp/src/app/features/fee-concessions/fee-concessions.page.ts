import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RightsService } from '../../core/rights/rights.service';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  CampusDto,
  CampusesClient,
  FeeConcessionDecision,
  FeeConcessionDto,
  FeeConcessionKind,
  FeeConcessionsClient,
  FeeConcessionStatus,
  FeeDiscountType,
  DecideFeeConcessionCommand,
  ModuleCode,
  ProposeFeeConcessionCommand,
  RevokeFeeConcessionCommand,
  StudentDirectoryItemDto,
  StudentsClient,
} from '../../web-api-client';

export const CONCESSION_KINDS: readonly FeeConcessionKind[] = [
  FeeConcessionKind.Sibling,
  FeeConcessionKind.Merit,
  FeeConcessionKind.Need,
  FeeConcessionKind.StaffChild,
  FeeConcessionKind.Waiver,
];

/**
 * Fee concessions of the school's students (Fees module, EDP-40): a list, a form to propose one, and buttons to approve,
 * reject or revoke it. The server decides what the user may do; the buttons only follow the user's rights.
 */
@Component({
  selector: 'app-fee-concessions-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  templateUrl: './fee-concessions.page.html',
  styleUrl: './fee-concessions.page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FeeConcessionsPage {
  private readonly concessions = inject(FeeConcessionsClient);
  private readonly students = inject(StudentsClient);
  private readonly campuses = inject(CampusesClient);
  private readonly rights = inject(RightsService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly kinds = CONCESSION_KINDS;
  protected readonly discountTypes = [FeeDiscountType.Percent, FeeDiscountType.Amount];
  protected readonly decisions = FeeConcessionDecision;
  protected readonly rows = signal<readonly FeeConcessionDto[]>([]);
  protected readonly studentList = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly campusList = signal<readonly CampusDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly canPropose = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Create));
  protected readonly canDecide = computed(() => this.rights.can(ModuleCode.Fees, AccessRight.Approve));

  protected readonly form = this.fb.nonNullable.group({
    studentId: ['', [Validators.required]],
    campusId: ['', [Validators.required]],
    kind: [FeeConcessionKind.Merit, [Validators.required]],
    discountType: [FeeDiscountType.Percent, [Validators.required]],
    value: [0, [Validators.required, Validators.min(0.01)]],
    validFrom: ['', [Validators.required]],
    validTo: ['', [Validators.required]],
    reason: ['', [Validators.required, Validators.maxLength(500)]],
  });

  constructor() {
    this.load();
    this.students.getDirectory(undefined, undefined).subscribe({
      next: (list) => this.studentList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
    this.campuses.getCampuses().subscribe({
      next: (list) => this.campusList.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected load(): void {
    this.concessions.getFeeConcessions(undefined, undefined, undefined).subscribe({
      next: (list) => this.rows.set(list),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  protected studentName(studentId: string): string {
    const student = this.studentList().find((s) => s.id === studentId);
    return student ? `${student.firstName} ${student.lastName}` : '';
  }

  protected kindLabel(kind: FeeConcessionKind): string {
    switch (kind) {
      case FeeConcessionKind.Sibling:
        return $localize`:@@feeConcessions.kind.sibling:Sibling discount`;
      case FeeConcessionKind.Merit:
        return $localize`:@@feeConcessions.kind.merit:Merit`;
      case FeeConcessionKind.Need:
        return $localize`:@@feeConcessions.kind.need:Need based`;
      case FeeConcessionKind.StaffChild:
        return $localize`:@@feeConcessions.kind.staffChild:Staff child`;
      case FeeConcessionKind.Waiver:
        return $localize`:@@feeConcessions.kind.waiver:Waiver`;
    }
  }

  protected statusLabel(status: FeeConcessionStatus): string {
    switch (status) {
      case FeeConcessionStatus.Pending:
        return $localize`:@@feeConcessions.status.pending:Pending`;
      case FeeConcessionStatus.Approved:
        return $localize`:@@feeConcessions.status.approved:Approved`;
      case FeeConcessionStatus.Rejected:
        return $localize`:@@feeConcessions.status.rejected:Rejected`;
      case FeeConcessionStatus.Revoked:
        return $localize`:@@feeConcessions.status.revoked:Revoked`;
    }
  }

  protected propose(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const from = new Date(value.validFrom);
    const to = new Date(value.validTo);
    if (value.discountType === FeeDiscountType.Percent && value.value > 100) {
      this.toast.error(new Error($localize`:@@feeConcessions.form.percentMax:A percentage discount cannot be more than 100.`));
      return;
    }
    if (to < from) {
      this.toast.error(new Error($localize`:@@feeConcessions.form.datesOrder:The end date cannot be before the start date.`));
      return;
    }
    this.busy.set(true);
    this.concessions
      .proposeFeeConcession(
        new ProposeFeeConcessionCommand({
          studentId: value.studentId,
          campusId: value.campusId,
          kind: value.kind,
          discountType: value.discountType,
          value: value.value,
          validFrom: from,
          validTo: to,
          reason: value.reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.form.reset({ studentId: '', campusId: '', kind: FeeConcessionKind.Merit, discountType: FeeDiscountType.Percent, value: 0, validFrom: '', validTo: '', reason: '' });
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.toast.error(error);
        },
      });
  }

  protected decide(row: FeeConcessionDto, decision: FeeConcessionDecision): void {
    this.busy.set(true);
    this.concessions.decideFeeConcession(row.id, new DecideFeeConcessionCommand({ concessionId: row.id, decision, reason: decision === FeeConcessionDecision.Approve ? 'Approved' : 'Rejected' })).subscribe({
      next: () => {
        this.busy.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected revoke(row: FeeConcessionDto): void {
    this.busy.set(true);
    this.concessions.revokeFeeConcession(row.id, new RevokeFeeConcessionCommand({ concessionId: row.id, reason: 'Revoked by the school' })).subscribe({
      next: () => {
        this.busy.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }
}
