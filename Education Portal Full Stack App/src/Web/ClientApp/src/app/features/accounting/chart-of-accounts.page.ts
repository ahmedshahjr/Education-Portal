import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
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
  accountFilterIsActive,
  AccountFilter,
  accountIndent,
  ACCOUNT_CODE_PATTERN,
  ACCOUNT_NAME_MAX_LENGTH,
  hasChildAccounts,
  isValidAccountName,
  visibleAccounts,
} from './chart-of-accounts.logic';
import { AccountRenameForm } from './account-rename-form';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';

/**
 * The school's chart of accounts (EDP-44): the accounts by number, indented by tier. A user with the Create right adds
 * an account or the standard chart; a user with the Edit right renames an account or switches it off. The server checks
 * every rule again; the form mirrors the number and name limits first.
 */
@Component({
  selector: 'app-chart-of-accounts-page',
  imports: [
    AppIconComponent,
    MatTableModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
    AccountRenameForm,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chart-of-accounts.page.html',
  styleUrl: './chart-of-accounts.page.css',
})
export class ChartOfAccountsPage {
  protected readonly expandLabel = $localize`:@@accounting.expand:Show child accounts`;
  protected readonly collapseLabel = $localize`:@@accounting.collapse:Hide child accounts`;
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

  /** The filters above the chart and the accounts whose children are folded away (EDP-44). */
  protected readonly search = signal('');
  protected readonly typeFilter = signal<AccountType | null>(null);
  protected readonly leafOnly = signal(false);
  protected readonly statusFilter = signal<'all' | 'active' | 'inactive'>('all');
  protected readonly collapsed = signal<ReadonlySet<string>>(new Set());
  protected readonly filter = computed<AccountFilter>(() => ({
    search: this.search(),
    type: this.typeFilter(),
    leafOnly: this.leafOnly(),
    status: this.statusFilter(),
  }));
  protected readonly filtering = computed(() => accountFilterIsActive(this.filter()));
  protected readonly shown = computed(() => visibleAccounts(this.accounts(), this.collapsed(), this.filter()));
  /** The account whose details are open under the table. */
  protected readonly selected = signal<LedgerAccountDto | null>(null);
  protected readonly selectedParent = computed(() => {
    const parentId = this.selected()?.parentId;
    return parentId ? (this.accounts().find((a) => a.id === parentId) ?? null) : null;
  });
  protected readonly selectedChildCount = computed(() => {
    const id = this.selected()?.id;
    return id ? this.accounts().filter((a) => a.parentId === id).length : 0;
  });

  protected toggleFold(account: LedgerAccountDto): void {
    this.collapsed.update((set) => {
      const next = new Set(set);
      if (next.has(account.id)) {
        next.delete(account.id);
      } else {
        next.add(account.id);
      }
      return next;
    });
  }

  protected isFolded(account: LedgerAccountDto): boolean {
    return this.collapsed().has(account.id);
  }

  protected hasChildren(account: LedgerAccountDto): boolean {
    return hasChildAccounts(this.accounts(), account.id);
  }

  /** Opens the account's details below the table. */
  protected showDetails(account: LedgerAccountDto): void {
    this.selected.set(account);
  }

  /** Shows the saved name at once and reloads the chart. */
  protected applyRename(account: LedgerAccountDto, name: string): void {
    this.selected.set({ ...account, name } as LedgerAccountDto);
    this.load();
  }

  protected closeDetails(): void {
    this.selected.set(null);
  }

  /** Starts a new account under this one: the add form takes this account as its parent. */
  protected addChild(account: LedgerAccountDto): void {
    this.form.patchValue({ parentId: account.id });
  }

  protected formatBalance(value: number): string {
    return value.toFixed(2);
  }

  protected readonly form = this.fb.nonNullable.group({
    parentId: [''],
    code: ['', [Validators.required, Validators.pattern(ACCOUNT_CODE_PATTERN)]],
    name: [
      '',
      [Validators.required, Validators.pattern(/\S/), Validators.maxLength(ACCOUNT_NAME_MAX_LENGTH)],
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
    if (this.form.invalid) {
      // The fields show their own messages; the banner is only for a name the form cannot show by itself.
      this.form.markAllAsTouched();
      if (!isValidAccountName(value.name)) {
        this.errors.set([
          $localize`:@@accounting.nameRequired:Enter a name of up to 100 characters.`,
        ]);
      }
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
