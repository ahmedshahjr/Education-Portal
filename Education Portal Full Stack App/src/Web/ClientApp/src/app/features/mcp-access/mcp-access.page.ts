import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { problemMessages } from '../../core/http/problem-details';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  McpSettingsClient,
  McpPlatformDto,
  McpSchoolAccessDto,
  SchoolMcpClient,
  SetGlobalMcpCommand,
  SetSchoolMcpBlockCommand,
} from '../../web-api-client';

/** The portal owner's switches for AI tool access (ADR-029): the whole portal, and a block for one school. */
@Component({
  selector: 'app-mcp-access-page',
  imports: [DataTableComponent, MatCardModule, MatSlideToggleModule, PageHeaderComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './mcp-access.page.html',
  styleUrl: './mcp-access.page.css',
})
export class McpAccessPage {
  private readonly settingsClient = inject(McpSettingsClient);
  private readonly schoolClient = inject(SchoolMcpClient);
  private readonly toast = inject(ToastService);

  protected readonly platform = signal<McpPlatformDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  private readonly schoolCell = viewChild.required<TemplateRef<DataTableCellContext<McpSchoolAccessDto>>>('schoolCell');
  private readonly blockedCell = viewChild.required<TemplateRef<DataTableCellContext<McpSchoolAccessDto>>>('blockedCell');

  protected readonly columns = computed<DataTableColumn<McpSchoolAccessDto>[]>(() => [
    { key: 'name', header: $localize`:@@mcpAccess.colSchool:School`, valueFn: (r) => r.name },
    { key: 'school', filter: true, header: $localize`:@@mcpAccess.colOwnSwitch:Switched on by the school`, valueFn: (r) => r.schoolEnabled ? $localize`:@@mcpAccess.yes:Yes` : $localize`:@@mcpAccess.no:No`, cell: this.schoolCell() },
    { key: 'blocked', filter: true, header: $localize`:@@mcpAccess.colBlocked:Blocked`, valueFn: (r) => r.blocked ? $localize`:@@mcpAccess.yes:Yes` : $localize`:@@mcpAccess.no:No`, cell: this.blockedCell() },
  ]);

  constructor() {
    this.load();
  }

  private load(): void {
    this.loadError.set(null);
    this.settingsClient.getMcpPlatform().subscribe({
      next: (platform) => this.platform.set(platform),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected setGlobal(enabled: boolean): void {
    this.settingsClient.setGlobalMcp(new SetGlobalMcpCommand({ enabled })).subscribe(this.afterSave());
  }

  protected setBlocked(school: McpSchoolAccessDto, blocked: boolean): void {
    this.schoolClient
      .setSchoolMcpBlock(school.schoolId, new SetSchoolMcpBlockCommand({ schoolId: school.schoolId, blocked }))
      .subscribe(this.afterSave());
  }

  private afterSave() {
    return {
      next: () => {
        this.toast.success($localize`:@@mcpAccess.saved:AI tool access saved.`);
        this.load();
      },
      error: (error: unknown) => {
        this.toast.error(error);
        this.load();
      },
    };
  }
}
