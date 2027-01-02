import { ComponentType } from '@angular/cdk/portal';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { CountriesClient, CountryDto, ModuleCode, ModuleDto, ModulesClient, PlanDto, PlansClient, PriceBookDto, PriceBooksClient, PriceDto } from '../../web-api-client';
import { PlanDialog, PlanDialogData } from './plan.dialog';
import { PriceBookDialog, PriceBookDialogData } from './price-book.dialog';
import { PriceDialog, PriceDialogData } from './price.dialog';

/**
 * The master tenant's pricing: the plans (named bundles of paid modules) and one price book per country, with the price of
 * each plan and each paid module for a monthly and a yearly billing cycle. A school's trial and subscriptions are priced from
 * its country's book. Adding and changing each opens a dialog.
 */
@Component({
  selector: 'app-pricing-page',
  imports: [MatButtonModule, MatCardModule, MatExpansionModule, AppIconComponent, PageHeaderComponent, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './pricing.page.html',
  styleUrl: './pricing.page.css',
})
export class PricingPage {
  private readonly plansClient = inject(PlansClient);
  private readonly bookClient = inject(PriceBooksClient);
  private readonly modulesClient = inject(ModulesClient);
  private readonly countriesClient = inject(CountriesClient);
  private readonly dialog = inject(MatDialog);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);

  protected readonly plans = signal<readonly PlanDto[] | null>(null);
  protected readonly books = signal<readonly PriceBookDto[] | null>(null);
  protected readonly modules = signal<readonly ModuleDto[]>([]);
  protected readonly countries = signal<readonly CountryDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);

  constructor() {
    this.loadAll();
  }

  protected loadAll(): void {
    this.loadError.set(null);
    this.plansClient.getPlans().subscribe({
      next: (plans) => this.plans.set(plans),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.bookClient.getPriceBooks().subscribe({
      next: (books) => this.books.set(books),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.modulesClient.getModules().subscribe({ next: (modules) => this.modules.set(modules) });
    this.countriesClient.getCountries(1, 100).subscribe({ next: (page) => this.countries.set(page.items) });
  }

  protected editPlan(plan?: PlanDto): void {
    this.openForm<PlanDialog, PlanDialogData>(PlanDialog, { plan, paidModules: this.paidModules() });
  }

  protected deletePlan(plan: PlanDto): void {
    this.confirm(
      $localize`:@@pricing.deletePlanTitle:Delete this plan?`,
      plan.name,
      $localize`:@@pricing.deletePlanMessage:Schools already on it keep their modules. The plan can no longer be chosen.`,
      () => this.run(this.plansClient.deletePlan(plan.id), $localize`:@@pricing.planDeleted:Plan deleted.`)
    );
  }

  protected editBook(book?: PriceBookDto): void {
    this.openForm<PriceBookDialog, PriceBookDialogData>(PriceBookDialog, { book, countries: this.countries() });
  }

  protected deleteBook(book: PriceBookDto): void {
    this.confirm(
      $localize`:@@pricing.deleteBookTitle:Delete this price book?`,
      `${book.countryCode} (${book.currencyCode})`,
      $localize`:@@pricing.deleteBookMessage:Schools in this country cannot be registered until a price book exists again.`,
      () => this.run(this.bookClient.deletePriceBook(book.id), $localize`:@@pricing.bookDeleted:Price book deleted.`)
    );
  }

  protected setPrice(book: PriceBookDto, price?: PriceDto): void {
    this.openForm<PriceDialog, PriceDialogData>(PriceDialog, { book, price, plans: this.plans() ?? [], paidModules: this.paidModules() });
  }

  protected removePrice(book: PriceBookDto, price: PriceDto): void {
    this.confirm(
      $localize`:@@pricing.removePriceTitle:Remove this price?`,
      `${this.priceTargetName(price)} (${book.countryCode}, ${price.billingCycle})`,
      $localize`:@@pricing.removePriceMessage:It can no longer be sold in this country on this billing cycle.`,
      () =>
        this.run(
          this.bookClient.removePrice(book.id, price.planCode, price.moduleCode, price.billingCycle),
          $localize`:@@pricing.priceRemoved:Price removed.`
        )
    );
  }

  /** The accessible names of the row buttons, each with its record. */
  protected editLabel(name: string): string {
    return $localize`:@@pricing.editNamed:Edit ${name}:NAME:`;
  }

  protected deleteLabel(name: string): string {
    return $localize`:@@pricing.deleteNamed:Delete ${name}:NAME:`;
  }

  protected bookName(book: PriceBookDto): string {
    return $localize`:@@pricing.bookNamed:price book ${book.countryCode}:COUNTRY:`;
  }

  protected setPriceLabel(book: PriceBookDto): string {
    return $localize`:@@pricing.setPriceIn:Set a price in ${book.countryCode}:COUNTRY:`;
  }

  protected priceName(book: PriceBookDto, price: PriceDto): string {
    return `${this.priceTargetName(price)}, ${book.countryCode}, ${price.billingCycle}`;
  }

  /** The paid modules, the ones a price can be set for. */
  protected paidModules(): readonly ModuleDto[] {
    return this.modules().filter((m) => !m.isCore);
  }

  private confirm(title: string, item: string, message: string, onConfirm: () => void): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title,
      item,
      message,
      confirmLabel: $localize`:@@pricing.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        onConfirm();
      }
    });
  }

  /** The names of a plan's paid modules, for display. */
  protected planModuleNames(plan: PlanDto): string {
    return plan.modules.map((code) => this.moduleName(code)).join(', ');
  }

  /** The name of a module by its code, for display. */
  protected moduleName(code: ModuleCode | string): string {
    return this.modules().find((m) => m.code === code)?.name ?? code;
  }

  /** The name of a price's plan or module, for display. */
  protected priceTargetName(price: PriceDto): string {
    if (price.planCode) {
      return this.plans()?.find((p) => p.code === price.planCode)?.name ?? price.planCode;
    }
    return this.moduleName(price.moduleCode ?? '');
  }

  private openForm<C, D>(form: ComponentType<C>, data: D): void {
    this.dialog
      .open<C, D, boolean>(form, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.loadAll();
        }
      });
  }

  private run(request: Observable<unknown>, done: string): void {
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.toast.success(done);
        this.loadAll();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.toast.error(problemMessages(error)[0]);
      },
    });
  }
}
