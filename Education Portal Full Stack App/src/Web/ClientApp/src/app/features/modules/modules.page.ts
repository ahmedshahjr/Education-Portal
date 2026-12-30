import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { ToastService } from '../../shared/services/toast.service';
import { problemMessages } from '../../core/http/problem-details';
import { moduleText, ModuleTextPipe } from '../../core/i18n/module-text.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ModuleCode, ModuleDto, ModulesClient, UpdateModuleCommand } from '../../web-api-client';

/**
 * Master portal: the module catalogue, what the platform sells. Core modules are in every subscription and always on;
 * paid modules are on only for the schools that get them. The Active switch turns a paid module off for every school.
 * Give paid modules to a school on the Schools page. Master tenant administrators only; the server enforces it.
 */
@Component({
  selector: 'app-modules-page',
  imports: [
    DataTableComponent,
    ModuleTextPipe,
    MatCardModule,
    MatSlideToggleModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './modules.page.html',
  styleUrl: './modules.page.css',
})
export class ModulesPage {
  private readonly client = inject(ModulesClient);
  private readonly toast = inject(ToastService);

  protected readonly modules = signal<readonly ModuleDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal<string | null>(null);

  private readonly byCode = computed(() => new Map((this.modules() ?? []).map((m) => [m.code, m])));

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<ModuleDto>>>('nameCell');
  private readonly kindCell = viewChild.required<TemplateRef<DataTableCellContext<ModuleDto>>>('kindCell');
  private readonly requiresCell = viewChild.required<TemplateRef<DataTableCellContext<ModuleDto>>>('requiresCell');
  private readonly isActiveCell = viewChild.required<TemplateRef<DataTableCellContext<ModuleDto>>>('isActiveCell');

  protected readonly columns = computed<DataTableColumn<ModuleDto>[]>(() => [
    { key: 'name', header: $localize`:@@modules.module:Module`, valueFn: (r) => `${moduleText(r)} ${r.code} ${moduleText(r, 'description')}`, cell: this.nameCell() },
    { key: 'kind', filter: true, header: $localize`:@@modules.kind:Kind`, valueFn: (r) => r.isCore ? $localize`:@@modules.core:Core` : $localize`:@@modules.paid:Paid`, cell: this.kindCell() },
    { key: 'requires', header: $localize`:@@modules.requires:Requires`, valueFn: (r) => r.requires.map((code) => this.nameOf(code)).join(', '), cell: this.requiresCell() },
    { key: 'isActive', filter: true, header: $localize`:@@modules.active:Active`, valueFn: (r) => r.isActive ? $localize`:@@modules.stateActive:Active` : $localize`:@@modules.stateInactive:Inactive`, cell: this.isActiveCell() },
  ]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.modules.set(null);
    this.client.getModules().subscribe({
      next: (modules) => this.modules.set(modules),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** A required module's name in the page's language. */
  protected nameOf(code: ModuleCode): string {
    return moduleText(this.byCode().get(code) ?? { code, name: code });
  }

  /** Saves the Active switch with the module's other fields unchanged; on an error the table shows the stored value again. */
  protected setActive(module: ModuleDto, isActive: boolean): void {
    this.saving.set(module.code);
    const command = new UpdateModuleCommand({
      name: module.name,
      description: module.description,
      isCore: module.isCore,
      sortOrder: module.sortOrder,
      isActive,
    });
    this.client.updateModule(module.code, command).subscribe({
      next: () => {
        this.saving.set(null);
        this.replace(new ModuleDto({ ...module, isActive }));
        this.toast.success($localize`:@@modules.saved:${moduleText(module)}:MODULE: saved`);
      },
      error: (error: unknown) => {
        this.saving.set(null);
        this.replace(new ModuleDto({ ...module }));
        this.toast.error(error);
      },
    });
  }

  private replace(updated: ModuleDto): void {
    this.modules.update((list) => list?.map((m) => (m.code === updated.code ? updated : m)) ?? null);
  }
}
