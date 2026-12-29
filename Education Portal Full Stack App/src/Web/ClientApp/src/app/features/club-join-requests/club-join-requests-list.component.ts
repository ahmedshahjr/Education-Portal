import { ChangeDetectionStrategy, Component, inject, input, OnInit, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { ToastService } from '../../shared/services/toast.service';
import { ClubJoinRequestDto, ClubsClient } from '../../web-api-client';

/**
 * The students' pending requests to join a club (EDP-17), for one club or for all of them. A coordinator approves a request,
 * which puts the student on the roster when the club has a free seat, or rejects it. The server checks the rights and the
 * campus on every decision.
 */
@Component({
  selector: 'app-club-join-requests-list',
  imports: [MatTableModule, MatButtonModule, MatCardModule, LoadingStateComponent, EmptyStateComponent, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-join-requests-list.component.html',
  styleUrl: './club-join-requests-list.component.css',
})
export class ClubJoinRequestsListComponent implements OnInit {
  private readonly clubs = inject(ClubsClient);
  private readonly toast = inject(ToastService);

  /** The club to show; every club when left out. */
  readonly clubId = input<string>();
  /** A request was approved or rejected. */
  readonly decided = output<void>();

  protected readonly requests = signal<readonly ClubJoinRequestDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.clubs.getJoinRequests(undefined, this.clubId()).subscribe({
      next: (items) => this.requests.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected approve(request: ClubJoinRequestDto): void {
    this.decide(request, true);
  }

  protected reject(request: ClubJoinRequestDto): void {
    this.decide(request, false);
  }

  private decide(request: ClubJoinRequestDto, approve: boolean): void {
    this.busyId.set(request.id);
    const call = approve
      ? this.clubs.approveJoinRequest(undefined, request.id)
      : this.clubs.rejectJoinRequest(undefined, request.id);
    call.subscribe({
      next: () => {
        this.busyId.set(null);
        this.toast.success(
          approve
            ? $localize`:@@clubJoin.approved:Request approved. The student is on the roster.`
            : $localize`:@@clubJoin.rejected:Request rejected.`,
        );
        this.load();
        this.decided.emit();
      },
      error: (error: unknown) => {
        this.busyId.set(null);
        this.toast.error(problemMessages(error)[0]);
      },
    });
  }
}
