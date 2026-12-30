import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { RouterLink } from '@angular/router';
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
  McpScope,
  McpSettingsClient,
  McpStatusDto,
  McpTokensClient,
  SetSchoolMcpCommand,
} from '../../web-api-client';

/**
 * The access tokens that let AI tools read the school's data (ADR-029): the school's on/off switch, the list and
 * revocation. A token is added on its own page.
 */
@Component({
  selector: 'app-access-tokens-page',
  imports: [
    DataTableComponent,
    MatButtonModule,
    MatCardModule,
    MatSlideToggleModule,
    LocalDatePipe,
    RouterLink,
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
  protected readonly revoked = ApiTokenState.Revoked;

  protected readonly tokens = signal<readonly ApiTokenDto[] | null>(null);
  protected readonly status = signal<McpStatusDto | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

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
