import { ChangeDetectionStrategy, Component, effect, inject, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ToastService } from '../../shared/services/toast.service';
import { AccountingClient, LedgerAccountDto, UpdateLedgerAccountCommand } from '../../web-api-client';
import { ACCOUNT_NAME_MAX_LENGTH } from './chart-of-accounts.logic';

/** Changes one account's name (EDP-44). The number, the type and the parent never change. */
@Component({
  selector: 'app-account-rename-form',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './account-rename-form.html',
  styleUrl: './account-rename-form.css',
})
export class AccountRenameForm {
  private readonly client = inject(AccountingClient);
  private readonly toast = inject(ToastService);

  readonly account = input.required<LedgerAccountDto>();
  readonly renamed = output<string>();

  protected readonly saving = signal(false);
  protected readonly nameMaxLength = ACCOUNT_NAME_MAX_LENGTH;
  protected readonly name = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(ACCOUNT_NAME_MAX_LENGTH)],
  });

  constructor() {
    effect(() => this.name.setValue(this.account().name));
  }

  protected save(): void {
    const account = this.account();
    const name = this.name.value.trim();
    if (this.name.invalid) {
      this.name.markAsTouched();
      return;
    }

    this.saving.set(true);
    this.client
      .updateAccount(undefined, account.id, new UpdateLedgerAccountCommand({ name, isActive: account.isActive }))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.renamed.emit(name);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
