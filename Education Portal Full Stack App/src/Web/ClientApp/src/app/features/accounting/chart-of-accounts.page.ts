import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccessRight,
  AccountingClient,
  AccountType,
  LedgerAccountDto,
  UpdateLedgerAccountCommand,
} from '../../web-api-client';
import {
  accountFilterIsActive,
  AccountFilter,
  accountIndent,
  hasChildAccounts,
  visibleAccounts,
} from './chart-of-accounts.logic';
import { AccountFormData, AccountFormDialog } from './account-form.dialog';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { FilterBarComponent } from '../../shared/components/filter-bar/filter-bar.component';

/**
 * The school's chart of accounts (EDP-44): the accounts by number, indented by tier. A user with the Create right adds
 * an account or the standard chart; a user with the Edit right renames an account or switches it off. Adding and renaming
 * open in a dialog. The server checks every rule again.
 */
@Component({
  selector: 'app-chart-of-accounts-page',
  imports: [
    AppIconComponent,
    MatTableModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    RouterLink,
    CreateFabComponent,
    FilterBarComponent,],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './chart-of-accounts.page.html',
  styleUrl: './chart-of-accounts.page.css',
})
export class ChartOfAccountsPage {
  protected readonly fabModule = MODULE_CODES.accounting;
  protected readonly expandLabel = $localize`:@@accounting.expand:Show child accounts`;
  protected readonly collapseLabel = $localize`:@@accounting.collapse:Hide child accounts`;
  private readonly client = inject(AccountingClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);

  /** What the user may do with the chart; the server checks it again. */
  protected readonly canAdd = computed(() => this.rights.can(MODULE_CODES.accounting, AccessRight.Create));
  protected readonly canEdit = computed(() => this.rights.can(MODULE_CODES.accounting, AccessRight.Edit));

  protected readonly accounts = signal<LedgerAccountDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errors = signal<string[]>([]);

  protected readonly accountTypes = Object.values(AccountType);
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

  protected closeDetails(): void {
    this.selected.set(null);
  }

  protected editLabel(account: LedgerAccountDto): string {
    return $localize`:@@accounting.editLabel:Edit ${account.code}:code: ${account.name}:name:`;
  }

  /** Adds an account, under this parent when one is named. */
  protected add(parentId?: string): void {
    this.openForm({ account: null, accounts: this.accounts(), parentId }).subscribe((name) => {
      if (name) {
        this.load();
      }
    });
  }

  /** Renames an account; its open details show the new name at once. */
  protected edit(account: LedgerAccountDto): void {
    this.openForm({ account, accounts: this.accounts() }).subscribe((name) => {
      if (!name) {
        return;
      }
      if (this.selected()?.id === account.id) {
        this.selected.set({ ...account, name } as LedgerAccountDto);
      }
      this.load();
    });
  }

  private openForm(data: AccountFormData) {
    return this.dialog.open<AccountFormDialog, AccountFormData, string>(AccountFormDialog, { ...FORM_DIALOG, data }).afterClosed();
  }

  protected formatBalance(value: number): string {
    return value.toFixed(2);
  }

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
