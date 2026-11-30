import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { TaskFilter, TaskItemDto, UpsertTaskRequestDto } from '../models/api.models';
import { extractApiErrorMessage } from '../utils/api-error.util';
import { PublicStatsService } from './public-stats.service';

@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly http = inject(HttpClient);
  private readonly publicStats = inject(PublicStatsService);
  private readonly tasksUrl = `${environment.apiBaseUrl}/tasks`;

  private readonly kpiSourceTasks = signal<TaskItemDto[]>([]);

  readonly tasks = signal<TaskItemDto[]>([]);
  readonly activeFilter = signal<TaskFilter>('All');
  readonly loading = signal<boolean>(false);
  readonly error = signal<string | null>(null);

  readonly totalCount = computed(() => this.kpiSourceTasks().length);
  readonly todoCount = computed(
    () => this.kpiSourceTasks().filter((task) => task.status === 'Todo').length,
  );
  readonly inProgressCount = computed(
    () => this.kpiSourceTasks().filter((task) => task.status === 'InProgress').length,
  );
  readonly doneCount = computed(
    () => this.kpiSourceTasks().filter((task) => task.status === 'Done').length,
  );

  resetState(): void {
    this.tasks.set([]);
    this.kpiSourceTasks.set([]);
    this.activeFilter.set('All');
    this.loading.set(false);
    this.error.set(null);
  }

  loadTasks(filter: TaskFilter = this.activeFilter()): void {
    this.activeFilter.set(filter);
    this.loading.set(true);
    this.error.set(null);

    let params = new HttpParams();
    if (filter !== 'All') {
      params = params.set('status', filter);
    }

    this.publicStats.refresh();

    this.http.get<TaskItemDto[]>(this.tasksUrl, { params }).subscribe({
      next: (items) => {
        const sorted = this.sortTasks(items);
        this.tasks.set(sorted);
        if (filter === 'All') {
          this.kpiSourceTasks.set(sorted);
        }
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.loading.set(false);
        if (err instanceof HttpErrorResponse && err.status === 401) {
          return;
        }
        this.error.set(extractApiErrorMessage(err, 'Failed to load tasks. Please try again.'));
      },
    });
  }

  createTask(payload: UpsertTaskRequestDto): Observable<TaskItemDto> {
    return this.http.post<TaskItemDto>(this.tasksUrl, payload).pipe(
      tap((created) => {
        this.error.set(null);
        const updatedKpi = this.sortTasks([...this.kpiSourceTasks(), created]);
        this.kpiSourceTasks.set(updatedKpi);

        const currentFilter = this.activeFilter();
        if (currentFilter === 'All' || currentFilter === created.status) {
          this.tasks.set(this.sortTasks([...this.tasks(), created]));
        }
        this.publicStats.refresh();
      }),
    );
  }

  updateTask(id: string, payload: UpsertTaskRequestDto): Observable<TaskItemDto> {
    return this.http.put<TaskItemDto>(`${this.tasksUrl}/${id}`, payload).pipe(
      tap((updated) => {
        this.error.set(null);
        const nextKpi = this.sortTasks(
          this.kpiSourceTasks().map((item) => (item.id === id ? updated : item)),
        );
        this.kpiSourceTasks.set(nextKpi);

        const currentFilter = this.activeFilter();
        const withoutOld = this.tasks().filter((item) => item.id !== id);
        if (currentFilter === 'All' || currentFilter === updated.status) {
          this.tasks.set(this.sortTasks([...withoutOld, updated]));
        } else {
          this.tasks.set(withoutOld);
        }
        this.publicStats.refresh();
      }),
    );
  }

  deleteTask(id: string): Observable<void> {
    return this.http.delete<void>(`${this.tasksUrl}/${id}`).pipe(
      tap(() => {
        this.error.set(null);
        this.kpiSourceTasks.set(this.kpiSourceTasks().filter((item) => item.id !== id));
        this.tasks.set(this.tasks().filter((item) => item.id !== id));
        this.publicStats.refresh();
      }),
    );
  }

  setActionError(err: unknown, fallbackMessage: string): void {
    if (err instanceof HttpErrorResponse && err.status === 401) {
      return;
    }
    this.error.set(extractApiErrorMessage(err, fallbackMessage));
  }

  clearError(): void {
    this.error.set(null);
  }

  private sortTasks(items: TaskItemDto[]): TaskItemDto[] {
    return [...items].sort((a, b) => {
      const dueCompare = a.dueDate.localeCompare(b.dueDate);
      if (dueCompare !== 0) {
        return dueCompare;
      }
      return b.createdAtUtc.localeCompare(a.createdAtUtc);
    });
  }
}
