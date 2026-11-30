import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { EMPTY, catchError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PublicStatsDto } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class PublicStatsService {
  private readonly http = inject(HttpClient);
  private readonly statsUrl = `${environment.apiBaseUrl}/tasks/public-stats`;

  readonly stats = signal<PublicStatsDto | null>(null);
  readonly loading = signal<boolean>(false);
  readonly offline = signal<boolean>(false);

  refresh(): void {
    this.loading.set(true);
    this.http
      .get<PublicStatsDto>(this.statsUrl)
      .pipe(
        catchError(() => {
          this.offline.set(true);
          this.loading.set(false);
          return EMPTY;
        }),
      )
      .subscribe((data) => {
        this.stats.set(data);
        this.offline.set(false);
        this.loading.set(false);
      });
  }
}
