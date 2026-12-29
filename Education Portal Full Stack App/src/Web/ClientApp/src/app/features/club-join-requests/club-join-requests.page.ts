import { ChangeDetectionStrategy, Component } from '@angular/core';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ClubJoinRequestsListComponent } from './club-join-requests-list.component';

/** Every pending request to join a club, on the campuses the user may see (EDP-17). */
@Component({
  selector: 'app-club-join-requests-page',
  imports: [PageHeaderComponent, ClubJoinRequestsListComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-join-requests.page.html',
})
export class ClubJoinRequestsPage {}
