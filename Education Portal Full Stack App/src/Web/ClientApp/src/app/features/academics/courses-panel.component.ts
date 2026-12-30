import { ChangeDetectionStrategy, Component, computed, inject, OnInit } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { filter } from 'rxjs';
import { RightsService } from '../../core/rights/rights.service';
import { DataTableColumn, DataTableComponent } from '../../shared/components/data-table/data-table.component';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { AccessRight, CourseDto, ModuleCode } from '../../web-api-client';
import { AcademicsLookups } from './academics-lookups.service';
import { offeringLabel, personName } from './academics.logic';
import { CourseFormDialog } from './course-form.dialog';

/** A course as the table shows it, with its class offering and teacher named. */
interface CourseRow {
  readonly id: string;
  readonly name: string;
  readonly offering: string;
  readonly teacher: string;
}

/** The courses of the school: each belongs to a class offering and is taught by one teacher. */
@Component({
  selector: 'app-courses-panel',
  imports: [MatButtonModule, MatCardModule, DataTableComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './courses-panel.component.html',
  styleUrl: './academics.css',
})
export class CoursesPanelComponent implements OnInit {
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly canAdd = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Create));

  protected readonly rows = computed<readonly CourseRow[]>(() => {
    const offerings = new Map(this.lookups.offerings().map((o) => [o.id, offeringLabel(o)]));
    const teachers = new Map(this.lookups.teachers().map((t) => [t.id, personName(t)]));
    return this.lookups.courses().map((course: CourseDto) => ({
      id: course.id,
      name: course.name,
      offering: offerings.get(course.classOfferingId) ?? '',
      teacher: teachers.get(course.teacherId) ?? '',
    }));
  });

  protected readonly columns: DataTableColumn<CourseRow>[] = [
    { key: 'name', header: $localize`:@@academics.colCourse:Course`, valueFn: (c) => c.name },
    { key: 'offering', filter: true, header: $localize`:@@academics.colOffering:Class`, valueFn: (c) => c.offering },
    { key: 'teacher', filter: true, header: $localize`:@@academics.colTeacher:Teacher`, valueFn: (c) => c.teacher },
  ];

  ngOnInit(): void {
    this.lookups.loadOfferings();
    this.lookups.loadTeachers();
    this.lookups.loadCourses();
  }

  protected openForm(): void {
    this.dialog
      .open<CourseFormDialog, unknown, boolean>(CourseFormDialog, FORM_DIALOG)
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.lookups.loadCourses());
  }
}
