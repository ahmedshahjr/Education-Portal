import { Directive, effect, inject, input, TemplateRef, ViewContainerRef } from '@angular/core';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, ModuleCode } from '../../web-api-client';

/**
 * Shows the element only when the signed-in user has the right in the module (on any campus), for example
 * `<button *appHasRight="[moduleCampus, rightCreate]">`. Display only: the server checks every request (SEC-AUTHZ-02).
 */
@Directive({ selector: '[appHasRight]' })
export class HasRightDirective {
  readonly appHasRight = input.required<readonly [ModuleCode, AccessRight]>();

  private readonly rights = inject(RightsService);
  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private shown = false;

  constructor() {
    effect(() => {
      const [module, right] = this.appHasRight();
      const allowed = this.rights.can(module, right);
      if (allowed && !this.shown) {
        this.container.createEmbeddedView(this.template);
        this.shown = true;
      } else if (!allowed && this.shown) {
        this.container.clear();
        this.shown = false;
      }
    });
  }
}
