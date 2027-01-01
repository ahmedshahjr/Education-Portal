import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { LayoutService } from '../../../core/layout/layout.service';
import { RightsService } from '../../../core/rights/rights.service';
import { AccessRight, ModuleCode } from '../../../web-api-client';
import { CreateFabComponent } from './create-fab.component';

describe('CreateFabComponent (UI-1.4)', () => {
  const setup = (canCreate: boolean) => {
    TestBed.configureTestingModule({
      imports: [CreateFabComponent],
      providers: [
        provideRouter([]),
        {
          provide: RightsService,
          useValue: {
            can: (module: ModuleCode, right: AccessRight) => canCreate && module === ModuleCode.Students && right === AccessRight.Create,
          },
        },
      ],
    });
    const fixture = TestBed.createComponent(CreateFabComponent);
    fixture.componentRef.setInput('module', ModuleCode.Students);
    fixture.componentRef.setInput('label', 'Add student');
    fixture.detectChanges();
    return { fixture, layout: TestBed.inject(LayoutService) };
  };

  it('hides the FAB when the user lacks the Create right', () => {
    const { fixture } = setup(false);
    expect(fixture.nativeElement.querySelector('.mm-create-fab')).toBeNull();
  });

  it('renders the FAB when the user has the Create right and emits pressed on click', () => {
    const { fixture } = setup(true);
    let clicked = false;
    fixture.componentInstance.pressed.subscribe(() => {
      clicked = true;
    });

    const btn = fixture.nativeElement.querySelector('button.mm-create-fab') as HTMLButtonElement | null;
    expect(btn).not.toBeNull();
    btn!.click();
    expect(clicked).toBe(true);
  });

  it('hides the FAB when the customizer or mobile drawer opens', () => {
    const { fixture, layout } = setup(true);
    expect(fixture.nativeElement.querySelector('.mm-create-fab')).not.toBeNull();

    layout.toggleCustomizer(true);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-create-fab')).toBeNull();

    layout.toggleCustomizer(false);
    layout.mobileDrawerOpen.set(true);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-create-fab')).toBeNull();
  });
});
