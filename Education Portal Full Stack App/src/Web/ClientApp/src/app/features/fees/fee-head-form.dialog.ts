import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccountingClient,
  CreateFeeHeadCommand,
  FeeHeadDto,
  FeeHeadsClient,
  FeeTaxClassification,
  LedgerAccountDto,
  UpdateFeeHeadCommand,
} from '../../web-api-client';
import { FEE_HEAD_CODE_MAX_LENGTH, FEE_HEAD_NAME_MAX_LENGTH, taxClassificationLabel } from './fee-heads.logic';

/** The fee head to edit, or null to add one. */
export interface FeeHeadFormData {
  readonly head: FeeHeadDto | null;
}

/** Adds or edits a fee head (EDP-39). Its code never changes, so it is read only while editing. Closes with true once saved. */
@Component({
  selector: 'app-fee-head-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './fee-head-form.dialog.html',
})
export class FeeHeadFormDialog {
  private readonly head = inject<FeeHeadFormData>(MAT_DIALOG_DATA).head;
  private readonly dialogRef = inject<MatDialogRef<FeeHeadFormDialog, boolean>>(MatDialogRef);
  private readonly heads = inject(FeeHeadsClient);
  private readonly accounting = inject(AccountingClient);
  private readonly modules = inject(ModulesService);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.head ? $localize`:@@fees.head.editHeading:Edit fee head` : $localize`:@@fees.head.addHeading:Add a fee head`;
  protected readonly taxOptions = Object.values(FeeTaxClassification);
  protected readonly taxLabel = taxClassificationLabel;
  protected readonly maxCode = FEE_HEAD_CODE_MAX_LENGTH;
  protected readonly maxName = FEE_HEAD_NAME_MAX_LENGTH;

  /** The active posting accounts a fee head can be linked to (EDP-39). */
  protected readonly accounts = signal<readonly LedgerAccountDto[]>([]);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    code: [{ value: this.head?.code ?? '', disabled: this.head !== null }, [Validators.required, Validators.maxLength(FEE_HEAD_CODE_MAX_LENGTH)]],
    name: [this.head?.name ?? '', [Validators.required, Validators.maxLength(FEE_HEAD_NAME_MAX_LENGTH)]],
    taxClassification: [this.head?.taxClassification ?? FeeTaxClassification.ZeroRated, Validators.required],
    ledgerAccountId: [this.head?.ledgerAccountId ?? ''],
  });

  constructor() {
    // A school without the Accounting module has no accounts to link, so none are asked for.
    if (this.modules.isEnabled(MODULE_CODES.accounting)) {
      this.accounting.getAccounts(undefined).subscribe({
        next: (list) => this.accounts.set(list.filter((a) => a.isActive && a.isPostingLeaf && !a.isSystemControl)),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
    }
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { code, name, taxClassification, ledgerAccountId } = this.form.getRawValue();
    const fields = { name, taxClassification, ledgerAccountId: ledgerAccountId || undefined };
    if (this.head) {
      const command = new UpdateFeeHeadCommand({ feeHeadId: this.head.id, isActive: this.head.isActive, ...fields });
      this.send(this.heads.updateFeeHead(this.head.id, command), $localize`:@@fees.head.updated:The fee head is saved.`);
    } else {
      this.send(this.heads.createFeeHead(new CreateFeeHeadCommand({ code, ...fields })), $localize`:@@fees.head.added:The fee head is added.`);
    }
  }

  private send(request: Observable<unknown>, done: string): void {
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success(done);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
