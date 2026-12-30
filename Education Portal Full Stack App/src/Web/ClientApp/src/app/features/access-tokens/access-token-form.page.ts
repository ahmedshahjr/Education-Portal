import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient, CreateApiTokenCommand, McpScope, McpTokensClient } from '../../web-api-client';

/** The server's limits (ApiToken and CreateApiTokenCommandValidator). */
const TOKEN_NAME_MAX_LENGTH = 100;
const TOKEN_MAX_LIFETIME_DAYS = 90;
const TOKEN_DEFAULT_LIFETIME_DAYS = 30;
const PASSWORD_MAX_LENGTH = 128;

/**
 * Adds an access token for an AI tool (ADR-029). The server keeps only the token's hash, so this page shows its text once,
 * in place of the form. The text lives in this page only: it is never put in the address, the browser's history or storage.
 */
@Component({
  selector: 'app-access-token-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './access-token-form.page.html',
  styleUrl: './access-token-form.page.css',
})
export class AccessTokenFormPage implements HasUnsavedChanges {
  private readonly tokens = inject(McpTokensClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = $localize`:@@apiTokens.addHeading:New access token`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@apiTokens.title:API tokens and MCP`, route: '/settings/api-tokens' },
    { label: this.heading },
  ];
  protected readonly limits = { name: TOKEN_NAME_MAX_LENGTH, days: TOKEN_MAX_LIFETIME_DAYS, password: PASSWORD_MAX_LENGTH };
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  /** The new token's text, until the user leaves the page. */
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

  constructor() {
    // A user without the Campuses right can still make a token for all their campuses.
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (campuses) => this.campuses.set(campuses),
        error: () => this.campuses.set([]),
      });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/settings/api-tokens']);
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.tokens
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
          // Clears the password too, and nothing is left to ask about when the user leaves.
          this.form.reset();
          this.createdToken.set(created.token);
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }

  protected copy(token: string): void {
    navigator.clipboard.writeText(token).then(
      () => this.toast.success($localize`:@@apiTokens.copied:Token copied.`),
      () => this.toast.error($localize`:@@apiTokens.copyFailed:The token could not be copied. Select it and copy it by hand.`),
    );
  }
}
