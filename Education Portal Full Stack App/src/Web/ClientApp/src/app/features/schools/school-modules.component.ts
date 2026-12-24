import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatSlideToggle, MatSlideToggleModule } from '@angular/material/slide-toggle';
import { ToastService } from '../../shared/services/toast.service';
import { problemMessages } from '../../core/http/problem-details';
import { ModuleTextPipe } from '../../core/i18n/module-text.pipe';
import { ConfirmDialogComponent, ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { SchoolModuleDto, SchoolsClient, SchoolSummaryDto, SetSchoolModuleCommand } from '../../web-api-client';

/**
 * Master portal: which modules one school can use, as switches. The master tenant can switch every module on or off for the
 * school, core and default modules included. A module the master switched off for every school cannot be turned on here.
 * Each change is checked on the server, which also keeps the school's audit trail (ADR-017).
 */
@Component({
  selector: 'app-school-modules',
  imports: [ModuleTextPipe, MatCardModule, MatSlideToggleModule, LoadingStateComponent, EmptyStateComponent, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-modules.component.html',
  styleUrl: './school-modules.component.css',
})
export class SchoolModulesComponent {
  private readonly schools = inject(SchoolsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);

  readonly school = input.required<SchoolSummaryDto>();

  protected readonly modules = signal<readonly SchoolModuleDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  constructor() {
    effect(() => {
      this.school();
      this.load();
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.modules.set(null);
    this.schools.getSchoolModules(this.school().id).subscribe({
      next: (modules) => this.modules.set(modules),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Turns a module on, or off after a confirm step. A refusal puts the switch back. */
  protected change(module: SchoolModuleDto, on: boolean, toggle: MatSlideToggle): void {
    if (on) {
      this.run(
        this.schools.setSchoolModule(this.school().id, module.code, new SetSchoolModuleCommand({ enabled: true })),
        $localize`:@@modules.added:Module turned on.`,
        module,
        toggle
      );
      return;
    }

    const data: ConfirmDialogData = {
      title: $localize`:@@modules.removeTitle:Turn this module off for the school?`,
      message: $localize`:@@modules.removeMessage:The school's users lose access to this module at once. Its data is kept.`,
      confirmLabel: $localize`:@@modules.remove:Turn off`,
    };
    this.dialog
      .open(ConfirmDialogComponent, { data, autoFocus: 'dialog' })
      .afterClosed()
      .subscribe((confirmed: boolean | undefined) => {
        if (confirmed === true) {
          this.run(
            this.schools.setSchoolModule(this.school().id, module.code, new SetSchoolModuleCommand({ enabled: false })),
            $localize`:@@modules.removed:Module turned off.`,
            module,
            toggle
          );
        } else {
          toggle.checked = true;
        }
      });
  }

  private run(request: ReturnType<SchoolsClient['setSchoolModule']>, done: string, module: SchoolModuleDto, toggle: MatSlideToggle): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        toggle.checked = module.isEnabled;
        this.toast.error(error);
        this.load();
      },
    });
  }
}
