import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { AuthService } from '../../core/auth/auth.service';
import {
  ApiTokenDto,
  ApiTokenState,
  CampusDto,
  CampusesClient,
  CreateApiTokenCommand,
  McpScope,
  McpSettingsClient,
  McpStatusDto,
  McpTokensClient,
  SetSchoolMcpCommand,
} from '../../web-api-client';

/** The server's limits (ApiToken and CreateApiTokenCommandValidator). */
export const TOKEN_NAME_MAX_LENGTH = 100;
export const TOKEN_MAX_LIFETIME_DAYS = 90;
export const TOKEN_DEFAULT_LIFETIME_DAYS = 30;
export const PASSWORD_MAX_LENGTH = 128;

/**
 * The access tokens that let AI tools read the school's data (ADR-029): the school's on/off switch, the list, a form to add a
 * token and revocation. A new token is shown once, because the server keeps only its hash.
 */
@Component({
  selector: 'app-access-tokens-page',
  imports: [
    DataTableComponent,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSlideToggleModule,
    LocalDatePipe,
    PageHeaderComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './access-tokens.page.html',
  styleUrl: './access-tokens.page.css',
})
export class AccessTokensPage {
  private readonly tokensClient = inject(McpTokensClient);
  private readonly settingsClient = inject(McpSettingsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toast = inject(ToastService);

  /** Only the school's administrator sees and changes the school's switch; the server checks it again. */
  protected readonly canSwitch = inject(AuthService).isAdministrator;
  protected readonly limits = { name: TOKEN_NAME_MAX_LENGTH, days: TOKEN_MAX_LIFETIME_DAYS };
  protected readonly passwordMaxLength = PASSWORD_MAX_LENGTH;
  protected readonly revoked = ApiTokenState.Revoked;

  protected readonly tokens = signal<readonly ApiTokenDto[] | null>(null);
  protected readonly status = signal<McpStatusDto | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly adding = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The new token's text, until the user dismisses it. It is never stored. */
  protected readonly createdToken = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(TOKEN_NAME_MAX_LENGTH)]],
    expiresInDays: [TOKEN_DEFAULT_LIFETIME_DAYS, [Validators.required, Validators.min(1), Validators.max(TOKEN_MAX_LIFETIME_DAYS), Validators.pattern(/^\d+$/)]],
    readStudents: [false],
    readFinance: [false],
    writeDrafts: [false],
    currentPassword: ['', [Validators.required, Validators.maxLength(PASSWORD_MAX_LENGTH)]],
    campusIds: [[] as string[]],
  });

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<ApiTokenDto>>>('nameCell');
  private readonly expiresCell = viewChild.required<TemplateRef<DataTableCellContext<ApiTokenDto>>>('expiresCell');
  private readonly lastUsedCell = viewChild.required<TemplateRef<DataTableCellContext<ApiTokenDto>>>('lastUsedCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<ApiTokenDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<ApiTokenDto>[]>(() => [
    { key: 'name', header: $localize`:@@apiTokens.colName:Name`, valueFn: (r) => `${r.name} ${r.prefix}`, cell: this.nameCell() },
    { key: 'owner', filter: true, header: $localize`:@@apiTokens.colOwner:Acts as`, valueFn: (r) => r.ownerName },
    { key: 'scopes', filter: true, header: $localize`:@@apiTokens.colScopes:Can`, valueFn: (r) => this.scopeNames(r) },
    { key: 'campuses', filter: true, header: $localize`:@@apiTokens.colCampuses:Campuses`, valueFn: (r) => this.campusNames(r) },
    { key: 'expires', header: $localize`:@@apiTokens.colExpires:Expires`, valueFn: (r) => r.expiresAt.toISOString(), cell: this.expiresCell() },
    { key: 'lastUsed', header: $localize`:@@apiTokens.colLastUsed:Last used`, valueFn: (r) => r.lastUsedAt?.toISOString() ?? '', cell: this.lastUsedCell() },
    { key: 'state', filter: true, header: $localize`:@@apiTokens.colState:Status`, valueFn: (r) => this.stateName(r) },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, stickyEnd: true, cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    if (this.canSwitch()) {
      this.settingsClient.getMcpStatus().subscribe({
        next: (status) => this.status.set(status),
        error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
      });
    }
    this.tokensClient.getMcpTokens().subscribe({
      next: (tokens) => this.tokens.set(tokens),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    // A user without the Campuses right can still make a token for all their campuses.
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => this.campuses.set(campuses),
      error: () => this.campuses.set([]),
    });
  }

  protected setEnabled(enabled: boolean): void {
    this.settingsClient.setSchoolMcp(new SetSchoolMcpCommand({ enabled })).subscribe({
      next: () => {
        this.toast.success($localize`:@@apiTokens.switchSaved:AI tool access saved.`);
        this.load();
      },
      error: (error: unknown) => {
        this.toast.error(error);
        this.load();
      },
    });
  }

  protected campusNames(token: ApiTokenDto): string {
    if (token.campusIds.length === 0) {
      return $localize`:@@apiTokens.allCampuses:All campuses`;
    }
    const names = new Map(this.campuses().map((campus) => [campus.id, campus.name]));
    return token.campusIds.map((id) => names.get(id) ?? id).join(', ');
  }

  protected scopeNames(token: ApiTokenDto): string {
    return token.scopes.map((scope) => this.scopeName(scope)).join(', ');
  }

  private scopeName(scope: McpScope): string {
    switch (scope) {
      case McpScope.McpStudentsRead:
        return $localize`:@@apiTokens.scopeStudents:Read students`;
      case McpScope.McpWriteDraft:
        return $localize`:@@apiTokens.scopeWrite:Create enquiries`;
      case McpScope.McpFinanceRead:
        return $localize`:@@apiTokens.scopeFinance:Read finance totals`;
      default:
        return $localize`:@@apiTokens.scopeRead:Read`;
    }
  }

  protected stateName(token: ApiTokenDto): string {
    switch (token.state) {
      case ApiTokenState.Revoked:
        return $localize`:@@apiTokens.stateRevoked:Revoked`;
      case ApiTokenState.Expired:
        return $localize`:@@apiTokens.stateExpired:Expired`;
      default:
        return $localize`:@@apiTokens.stateActive:Active`;
    }
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.createdToken.set(null);
    this.form.reset();
    this.adding.set(true);
  }

  protected cancelAdd(): void {
    this.adding.set(false);
    this.errors.set([]);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.tokensClient
      .createMcpToken(
        new CreateApiTokenCommand({
          name: value.name.trim(),
          expiresInDays: Number(value.expiresInDays),
          scopes: [
            McpScope.McpRead,
            ...(value.readStudents ? [McpScope.McpStudentsRead] : []),
            ...(value.readFinance ? [McpScope.McpFinanceRead] : []),
            ...(value.writeDrafts ? [McpScope.McpWriteDraft] : []),
          ],
          currentPassword: value.currentPassword,
          campusIds: value.campusIds,
        }),
      )
      .subscribe({
        next: (created) => {
          this.busy.set(false);
          this.adding.set(false);
          this.form.reset();
          this.createdToken.set(created.token);
          this.load();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }

  protected copy(token: string): void {
    navigator.clipboard.writeText(token).then(
      () => this.toast.success($localize`:@@apiTokens.copied:Token copied.`),
      () => this.toast.error($localize`:@@apiTokens.copyFailed:The token could not be copied. Select it and copy it by hand.`),
    );
  }

  protected revoke(token: ApiTokenDto): void {
    const data: ConfirmDialogData = {
      kind: 'warning',
      title: $localize`:@@apiTokens.revokeTitle:Revoke this token?`,
      item: token.name,
      message: $localize`:@@apiTokens.revokeMessage:The AI tool that uses it loses access at once. This cannot be undone.`,
      confirmLabel: $localize`:@@apiTokens.revoke:Revoke`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed !== true) {
        return;
      }
      this.tokensClient.revokeMcpToken(token.id).subscribe({
        next: () => {
          this.toast.success($localize`:@@apiTokens.revoked:Token revoked.`);
          this.load();
        },
        error: (error: unknown) => this.toast.error(error),
      });
    });
  }
}
