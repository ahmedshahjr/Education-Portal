import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, Observable, of } from 'rxjs';
import { catchError, map, switchMap } from 'rxjs/operators';
import { problemMessages } from '../../core/http/problem-details';
import { ModuleTextPipe } from '../../core/i18n/module-text.pipe';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CampusesClient, CreateRoleCommand, ModuleCode, ModulesClient, SchoolRoleDto, SchoolRolesClient, UpdateRoleCommand } from '../../web-api-client';
import { RoleFormBase } from './role-form.base';

/**
 * A role on its own page: `/roles/new` adds one, `/roles/:id` changes one. A role's rights are a grid with a row per module,
 * which is too large for a dialog (ADR-024), so both go to a page. Saving returns to the list.
 */
@Component({
  selector: 'app-role-page',
  imports: [MatTableModule, ReactiveFormsModule, ModuleTextPipe, MatFormFieldModule, MatInputModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './role-page.component.html',
  styleUrl: './role-page.component.css',
})
export class RolePageComponent extends RoleFormBase implements HasUnsavedChanges {
  private readonly rolesClient = inject(SchoolRolesClient);
  private readonly modulesClient = inject(ModulesClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly busy = signal(false);
  protected readonly loading = signal(true);
  protected readonly errors = signal<readonly string[]>([]);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The role id from the URL, or null when adding (`/roles/new` has no id). */
  private readonly roleId = this.route.snapshot.paramMap.get('id');
  private readonly roleName = signal('');
  protected readonly heading = this.roleId ? $localize`:@@roles.editHeading:Edit role` : $localize`:@@roles.addHeading:Add a role`;
  protected readonly subtitle = computed(() => this.roleName() || $localize`:@@form.requiredHint:Fields marked * are required.`);
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@roles.title:Roles`, route: '/roles' },
    { label: this.heading },
  ];

  /** The columns of the rights grid: the module, one per right, and the campus limits when the school has several campuses. */
  protected get matrixColumns(): string[] {
    return ['module', ...this.rights.map((right) => right.key), ...(this.multiCampus ? ['campuses'] : [])];
  }

  constructor() {
    super({
      canView: $localize`:@@roles.right.view:View`,
      canCreate: $localize`:@@roles.right.create:Create`,
      canEdit: $localize`:@@roles.right.edit:Edit`,
      canDelete: $localize`:@@roles.right.delete:Delete`,
      canApprove: $localize`:@@roles.right.approve:Approve`,
      canExport: $localize`:@@roles.right.export:Export`,
      canUnmask: $localize`:@@roles.right.unmask:Unmask`,
    });

    const roleId = this.roleId;

    forkJoin({
      codes: this.modulesClient.getEnabledModules(),
      campuses: this.campusesClient.getCampuses(),
      role: roleId
        ? this.rolesClient.getRoles().pipe(map((roles) => roles.find((r) => r.id === roleId) ?? null))
        : of<SchoolRoleDto | null>(null),
    })
      .pipe(catchError((error: unknown) => {
        this.errors.set(problemMessages(error));
        this.loading.set(false);
        return of(null);
      }))
      .subscribe((loaded) => {
        if (!loaded) {
          return;
        }
        if (roleId && loaded.role === null) {
          this.errors.set([$localize`:@@roles.notFound:This role was not found.`]);
        }
        this.roleName.set(loaded.role?.name ?? '');
        this.applyRole(loaded.role, loaded.codes.map((code: ModuleCode) => ({ code })), loaded.campuses);
        this.loading.set(false);
      });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/roles']);
  }

  protected save(): void {
    if (this.busy() || this.loading() || (this.roleId !== null && this.role === null) || !readyToSave(this.form, this.host)) {
      return;
    }

    const result = this.buildResult();
    this.busy.set(true);
    this.errors.set([]);
    const fields = { name: result.name, description: result.description, permissions: result.permissions };
    const request: Observable<unknown> = this.role
      ? this.rolesClient.updateRole(this.role.id, new UpdateRoleCommand({ ...fields, id: this.role.id }))
      : this.rolesClient.createRole(new CreateRoleCommand(fields));

    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(this.role ? $localize`:@@roles.saved:Role saved.` : $localize`:@@roles.added:Role added.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }
}
