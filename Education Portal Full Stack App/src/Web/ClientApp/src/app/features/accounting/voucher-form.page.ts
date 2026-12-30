import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  AccountingClient,
  CampusDto,
  CampusesClient,
  JournalLineInput,
  JournalVouchersClient,
  LedgerAccountDto,
  PostJournalVoucherCommand,
  VoucherType,
} from '../../web-api-client';
import { hasAtMostTwoDecimals, isVoucherBalanced, VoucherLineDraft } from './vouchers.logic';

const LIST = '/journal-vouchers';

/**
 * Posts a balanced journal voucher on a campus (EDP-45). It holds a grid of lines, so it is a page (ADR-024). A posted voucher
 * is never edited, only reversed. The form mirrors the server's balance and line rules before a request is sent.
 */
@Component({
  selector: 'app-voucher-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './voucher-form.page.html',
  styleUrl: './voucher-form.page.css',
})
export class VoucherFormPage implements HasUnsavedChanges {
  private readonly vouchers = inject(JournalVouchersClient);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = $localize`:@@vouchers.postTitle:Post a voucher`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@vouchers.title:Journal vouchers`, route: LIST },
    { label: this.heading },
  ];
  protected readonly voucherTypes = Object.values(VoucherType);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  private readonly accounts = signal<readonly LedgerAccountDto[]>([]);
  /** Only active accounts without sub-accounts take an entry. */
  protected readonly postingAccounts = computed(() => this.accounts().filter((account) => account.isPostingLeaf && account.isActive));
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = this.fb.nonNullable.group({
    type: [VoucherType.Journal as VoucherType, Validators.required],
    campusId: ['', Validators.required],
    entryDate: [null as Date | null, Validators.required],
    narration: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(250)]],
    lines: this.fb.array([this.lineGroup(), this.lineGroup()]),
  });

  constructor() {
    inject(AccountingClient)
      .getAccounts(undefined)
      .subscribe({
        next: (accounts) => this.accounts.set(accounts),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (campuses) => this.campuses.set(campuses),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate([LIST]);
  }

  protected addLine(): void {
    this.form.controls.lines.push(this.lineGroup());
    this.form.markAsDirty();
  }

  protected removeLine(index: number): void {
    const { lines } = this.form.controls;
    if (lines.length > 2) {
      lines.removeAt(index);
      this.form.markAsDirty();
    }
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { type, campusId, entryDate, narration } = this.form.getRawValue();
    const lines = this.drafts();
    if (!isVoucherBalanced(lines)) {
      this.refuse([$localize`:@@vouchers.unbalanced:The debits and credits must be equal, with at least two lines, each with a debit or a credit.`]);
      return;
    }
    if (!lines.every((line) => hasAtMostTwoDecimals(line.debit) && hasAtMostTwoDecimals(line.credit))) {
      this.refuse([$localize`:@@vouchers.decimals:Amounts can have at most two decimal places.`]);
      return;
    }

    this.busy.set(true);
    this.errors.set([]);
    const command = new PostJournalVoucherCommand({
      campusId,
      type,
      entryDate: entryDate ?? undefined,
      narration: narration.trim(),
      lines: lines.map((line) => new JournalLineInput({ ...line })),
    });
    this.vouchers.postVoucher(undefined, command).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@vouchers.postedDone:The voucher is posted.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.refuse(problemMessages(error));
      },
    });
  }

  private refuse(messages: readonly string[]): void {
    this.errors.set(messages);
    this.host.scrollIntoView?.({ block: 'start' });
  }

  /** The lines as they are sent: an amount left empty is zero. */
  private drafts(): VoucherLineDraft[] {
    return this.form.controls.lines.getRawValue().map(({ accountId, debit, credit }) => ({
      accountId,
      debit: Number(debit ?? 0),
      credit: Number(credit ?? 0),
    }));
  }

  private lineGroup() {
    return this.fb.nonNullable.group({
      accountId: ['', Validators.required],
      debit: [0 as number | null],
      credit: [0 as number | null],
    });
  }
}
