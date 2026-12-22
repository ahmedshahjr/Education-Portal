import { inject, Injectable, signal } from '@angular/core';
import { Observable, of } from 'rxjs';
import { catchError, map, tap } from 'rxjs/operators';
import { PublicSiteClient, PublicSiteDto } from '../../web-api-client';

/**
 * The published microsite of the school on this domain, loaded once for an anonymous visitor. It is null when the
 * school has not published (the server answers 404), so the visitor is sent to the sign-in page instead.
 */
@Injectable({ providedIn: 'root' })
export class PublicSiteStore {
  private readonly client = inject(PublicSiteClient);

  readonly site = signal<PublicSiteDto | null>(null);

  /** Loads the page and remembers it. Resolves to null when there is no published page or the request fails. */
  load(): Observable<PublicSiteDto | null> {
    return this.client.getPublicSite().pipe(
      map((site) => site ?? null),
      tap((site) => this.site.set(site)),
      catchError(() => {
        this.site.set(null);
        return of(null);
      }),
    );
  }
}
