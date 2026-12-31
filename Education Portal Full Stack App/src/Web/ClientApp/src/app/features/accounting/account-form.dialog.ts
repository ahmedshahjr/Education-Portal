import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccountingClient, AccountType, CreateLedgerAccountCommand, LedgerAccountDto, UpdateLedgerAccountCommand } from '../../web-api-client';
import { ACCOUNT_CODE_PATTERN, ACCOUNT_NAME_MAX_LENGTH } from './chart-of-accounts.logic';

export interface AccountFormData {
  /** The account to rename, or null to add one. */
  readonly account: LedgerAccountDto | null;
  /** The accounts a new one can be put under. */
  readonly accounts: readonly LedgerAccountDto[];
  /** The parent a new account starts with; none for the top level. */
  readonly parentId?: string;
}

/**
 * Adds an account or renames one (EDP-44). The number, the type and the parent never change, so they are read only while
 * renaming. Closes with the saved name.
 */
@Component({
  selector: 'app-account-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './account-form.dialog.html',
})
export class AccountFormDialog {
  protected readonly data = inject<AccountFormData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AccountFormDialog, string>>(MatDialogRef);
  private readonly client = inject(AccountingClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.data.account
    ? $localize`:@@accounting.editTitle:Edit the account`
    : $localize`:@@accounting.addTitle:Add an account`;
  protected readonly accountTypes = Object.values(AccountType);
  protected readonly nameMaxLength = ACCOUNT_NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    parentId: [this.data.account?.parentId ?? this.data.parentId ?? ''],
    code: [this.data.account?.code ?? '', [Validators.required, Validators.pattern(ACCOUNT_CODE_PATTERN)]],
    name: [this.data.account?.name ?? '', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(ACCOUNT_NAME_MAX_LENGTH)]],
    type: [this.data.account?.type ?? AccountType.Asset, Validators.required],
  });

  constructor() {
    if (this.data.account) {
      const { parentId, code, type } = this.form.controls;
      [parentId, code, type].forEach((control) => control.disable());
    }
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { parentId, code, type, ...value } = this.form.getRawValue();
    const name = value.name.trim();
    const { account } = this.data;
    if (account) {
      this.send(
        this.client.updateAccount(undefined, account.id, new UpdateLedgerAccountCommand({ name, isActive: account.isActive })),
        name,
        $localize`:@@accounting.renamed:The account is saved.`,
      );
    } else {
      this.send(
        this.client.createAccount(undefined, new CreateLedgerAccountCommand({ parentId: parentId || undefined, code, name, type })),
        name,
        $localize`:@@accounting.added:The account is added.`,
      );
    }
  }

  private send(request: Observable<unknown>, name: string, done: string): void {
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success(done);
        this.dialogRef.close(name);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
