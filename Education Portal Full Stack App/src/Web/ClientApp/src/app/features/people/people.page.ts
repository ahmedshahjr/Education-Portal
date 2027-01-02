import { ChangeDetectionStrategy, Component, computed, inject, signal, TemplateRef, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { ToastService } from '../../shared/services/toast.service';
import { Observable } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { DataTableCellContext, DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { CreateFabComponent } from '../../shared/components/create-fab/create-fab.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { AccessRight, ModuleCode, UserDetailsClient, UserDetailsDto } from '../../web-api-client';

/**
 * The users of the school (principals, teachers and other staff, the Staff module), as a table. The type column filters by type.
 * Add and edit open the person's own page (`/people/new`, `/people/:id`), since people are large entities (ADR-024). The
 * delete icon asks first. A deleted user is hidden everywhere, and a principal of a campus can be deleted only after
 * another principal is chosen there (the server refuses it, and the message is shown).
 */
@Component({
  selector: 'app-people-page',
  imports: [
    MatButtonModule,
    MatCardModule,
    RouterLink,
    PageHeaderComponent,
    EmptyStateComponent,
    StatusBadgeComponent,
    AppIconComponent,
    DataTableComponent,
    CreateFabComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './people.page.html',
  styleUrl: './people.page.css',
})
export class PeoplePage {
  protected readonly staffModule = ModuleCode.Staff;
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly rights = inject(RightsService);

  /** Only a school administrator adds or deletes a user; the server checks it again. */
  protected readonly isAdministrator = inject(AuthService).isAdministrator;
  /** The person's page also verifies and reveals an identity number, so those rights open it too (EDP-27). */
  protected readonly canOpen = computed(
    () => this.isAdministrator() || this.rights.can(ModuleCode.Staff, AccessRight.Edit) || this.rights.can(ModuleCode.Staff, AccessRight.Unmask),
  );

  protected readonly people = signal<readonly UserDetailsDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  private readonly nameCell = viewChild.required<TemplateRef<DataTableCellContext<UserDetailsDto>>>('nameCell');
  private readonly typeCell = viewChild.required<TemplateRef<DataTableCellContext<UserDetailsDto>>>('typeCell');
  private readonly actionsCell = viewChild.required<TemplateRef<DataTableCellContext<UserDetailsDto>>>('actionsCell');

  protected readonly columns = computed<DataTableColumn<UserDetailsDto>[]>(() => [
    {
      key: 'name',
      header: $localize`:@@people.colName:Name`,
      valueFn: (p) => this.fullName(p),
      cell: this.nameCell(),
    },
    { key: 'type', filter: true, header: $localize`:@@people.userType:Type`, valueFn: (p) => p.userType, cell: this.typeCell() },
    { key: 'phone', header: $localize`:@@people.phone:Phone`, valueFn: (p) => p.phone ?? '' },
    { key: 'actions', header: $localize`:@@common.actions:Actions`, sortable: false, align: 'right', cell: this.actionsCell() },
  ]);

  constructor() {
    this.load();
  }

  /** The name as the table shows it. */
  protected fullName(person: UserDetailsDto): string {
    return `${person.firstName}${person.middleName ? ' ' + person.middleName : ''} ${person.lastName}`;
  }

  protected load(): void {
    this.loadError.set(null);
    this.people.set(null);
    this.peopleClient.getUserDetails(undefined).subscribe({
      next: (people) => this.people.set(people),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Asks first. The user is hidden everywhere; the server refuses a principal of a campus. */
  protected confirmDelete(person: UserDetailsDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@people.deleteTitle:Delete this user?`,
      item: this.fullName(person),
      message: $localize`:@@people.deleteMessage:The user is hidden from the school. A principal of a campus must be replaced there first.`,
      confirmLabel: $localize`:@@people.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.run(this.peopleClient.deleteUserDetails(person.id), $localize`:@@people.deleted:User deleted.`);
      }
    });
  }

  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected editUserAria(name: string): string {
    return $localize`:@@people.editUser:Edit ${name}:INTERPOLATION:`;
  }

  protected deleteUserAria(name: string): string {
    return $localize`:@@people.deleteUser:Delete ${name}:INTERPOLATION:`;
  }
}
