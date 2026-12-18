import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccountingClient,
  AccountType,
  CreateLedgerAccountCommand,
  LedgerAccountDto,
  UpdateLedgerAccountCommand,
} from '../../web-api-client';
import {
  accountIndent,
  ACCOUNT_CODE_PATTERN,
  ACCOUNT_NAME_MAX_LENGTH,
  isValidAccountName,
} from './chart-of-accounts.logic';

/**
 * The school's chart of accounts (EDP-44): the accounts by number, indented by tier. A user with the Create right adds
 * an account or the standard chart; a user with the Edit right renames an account or switches it off. The server checks
 * every rule again; the form mirrors the number and name limits first.
 */
@Component({
  selector: 'app-chart-of-accounts-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chart-of-accounts.page.html',
  styleUrl: './chart-of-accounts.page.css',
})
export class ChartOfAccountsPage {
  private readonly client = inject(AccountingClient);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);

  protected readonly accounts = signal<LedgerAccountDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected readonly accountTypes = Object.values(AccountType);
  protected readonly nameMaxLength = ACCOUNT_NAME_MAX_LENGTH;
  protected readonly indent = accountIndent;

  protected readonly form = this.fb.nonNullable.group({
    parentId: [''],
    code: ['', [Validators.required, Validators.pattern(ACCOUNT_CODE_PATTERN)]],
    name: [
      '',
      [Validators.required, Validators.maxLength(ACCOUNT_NAME_MAX_LENGTH)],
    ],
    type: [AccountType.Asset as AccountType, Validators.required],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.client.getAccounts(undefined).subscribe({
      next: (accounts) => {
        this.accounts.set(accounts);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.errors.set(problemMessages(error));
        this.loading.set(false);
      },
    });
  }

  /** Adds the standard chart of accounts; running it again adds only the missing accounts. */
  protected seedStandardChart(): void {
    this.saving.set(true);
    this.client.ensureDefaultChart(undefined).subscribe({
      next: () => {
        this.saving.set(false);
        this.load();
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(error);
      },
    });
  }

  protected add(): void {
    const value = this.form.getRawValue();
    this.errors.set([]);
    if (this.form.invalid || !isValidAccountName(value.name)) {
      this.form.markAllAsTouched();
      this.errors.set([
        $localize`:@@accounting.nameRequired:Enter a name of up to 100 characters.`,
      ]);
      return;
    }

    this.saving.set(true);
    this.client
      .createAccount(
        undefined,
        new CreateLedgerAccountCommand({
          parentId: value.parentId || undefined,
          code: value.code,
          name: value.name.trim(),
          type: value.type,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.reset({
            parentId: '',
            code: '',
            name: '',
            type: AccountType.Asset,
          });
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  /** Switches an account on or off. A system control account stays on; the server refuses the change otherwise. */
  protected toggle(account: LedgerAccountDto): void {
    this.saving.set(true);
    this.client
      .updateAccount(
        undefined,
        account.id,
        new UpdateLedgerAccountCommand({
          name: account.name,
          isActive: !account.isActive,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.load();
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(error);
        },
      });
  }
}
