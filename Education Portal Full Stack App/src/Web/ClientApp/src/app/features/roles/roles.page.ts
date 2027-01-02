import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { ToastService } from '../../shared/services/toast.service';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { problemMessages } from '../../core/http/problem-details';
import { moduleText } from '../../core/i18n/module-text.pipe';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ModuleCode, ModulesClient, SchoolRoleDto, SchoolRolesClient } from '../../web-api-client';
import { Right, RIGHT_KEYS } from './role-rights';
import type { RoleModule } from './role-form.base';

/**
 * The school's roles and what each one may do in each of its modules, as a table with one column per module. Adding and
 * changing a role have their own page (`RolePageComponent`), for the school's administrators only. A built-in role keeps its name and cannot be deleted, so it has
 * no delete button. Only the modules the school has are offered; the server refuses a right in a module that is off.
 */
@Component({
  selector: 'app-roles-page',
  imports: [
    MatButtonModule,
    MatCardModule,
    PageHeaderComponent,
    EmptyStateComponent,
    AppIconComponent,
    DataTableComponent,
    StatusBadgeComponent,
    CreateFabComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './roles.page.html',
  styleUrl: './roles.page.css',
})
export class RolesPage {
  protected readonly rolesModule = ModuleCode.UsersRoles;
  private readonly rolesClient = inject(SchoolRolesClient);
  private readonly modulesClient = inject(ModulesClient);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly router = inject(Router);
  /** Only the school's administrators may change roles, whatever rights their role gives; the server checks it again. */
  protected readonly canChange = inject(AuthService).isAdministrator;

  protected readonly roles = signal<readonly SchoolRoleDto[] | null>(null);
  /** The modules the school has, by code. Names come from the code, so the master-only module catalogue is not needed. */
  protected readonly modules = signal<readonly RoleModule[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  private readonly rightLabels: Record<Right, string> = {
    canView: $localize`:@@roles.right.view:View`,
    canCreate: $localize`:@@roles.right.create:Create`,
    canEdit: $localize`:@@roles.right.edit:Edit`,
    canDelete: $localize`:@@roles.right.delete:Delete`,
    canApprove: $localize`:@@roles.right.approve:Approve`,
    canExport: $localize`:@@roles.right.export:Export`,
    canUnmask: $localize`:@@roles.right.unmask:Unmask`,
  };

  protected readonly rights: readonly { key: Right; label: string }[] = RIGHT_KEYS.map((key) => ({ key, label: this.rightLabels[key] }));

  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolRoleDto>>>('actionsCell');
  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<SchoolRoleDto>>>('nameCell');

  /** The name column, then one column per module of the school, then the actions. */
  protected readonly columns = computed<DataTableColumn<SchoolRoleDto>[]>(() => [
    { key: 'name', header: $localize`:@@roles.colName:Role`, valueFn: (r) => r.name, cell: this.nameCell() },
    ...this.modules().map<DataTableColumn<SchoolRoleDto>>((module) => ({
      key: `module:${module.code}`,
      header: moduleText(module),
      valueFn: (role) => this.rightsOf(role, module.code),
    })),
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.roles.set(null);
    this.rolesClient.getRoles().subscribe({
      next: (roles) => this.roles.set(roles),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    // Any signed-in user of the school may read the modules it has (GET /api/Modules is the master's catalogue only).
    this.modulesClient.getEnabledModules().subscribe({
      next: (codes: ModuleCode[]) => this.modules.set(codes.map((code) => ({ code }))),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Adding a role has its own page: `/roles/new`. */
  protected addRole(): void {
    this.router.navigate(['/roles', 'new']);
  }

  /** Changing a role has its own page too: a role's rights are a grid too large for a dialog (ADR-024). */
  protected editRole(role: SchoolRoleDto): void {
    this.router.navigate(['/roles', role.id]);
  }

  protected confirmDelete(role: SchoolRoleDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@roles.deleteTitle:Delete this role?`,
      item: role.name,
      message: $localize`:@@roles.deleteMessage:The staff who had it lose its rights at once.`,
      confirmLabel: $localize`:@@roles.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.run(this.rolesClient.deleteRole(role.id), $localize`:@@roles.deleted:Role deleted.`);
      }
    });
  }

  /** The rights of a role in one module, as text for the table. */
  protected rightsOf(role: SchoolRoleDto, module: string): string {
    const permission = role.permissions.find((p) => p.module === module);
    if (!permission) {
      return '—';
    }
    const names = this.rights.filter((r) => permission[r.key]).map((r) => r.label);
    return names.length > 0 ? names.join(', ') : '—';
  }

  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(error);
      },
    });
  }

  protected editRoleAria(name: string): string {
    return $localize`:@@roles.editRole:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteRoleAria(name: string): string {
    return $localize`:@@roles.deleteRole:Delete ${name}:INTERPOLATION:`;
  }
}
