import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import {
  TaskFilter,
  TaskItemDto,
  TaskStatus,
  UpsertTaskRequestDto,
} from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { TaskService } from '../../core/services/task.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { TaskCardComponent } from './task-card/task-card.component';
import { TaskFormModalComponent } from './task-form-modal/task-form-modal.component';

interface FilterTabOption {
  value: TaskFilter;
  label: string;
}

@Component({
  selector: 'app-tasks-dashboard',
  imports: [TaskCardComponent, TaskFormModalComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="dashboard-container">
      <section class="dashboard-hero">
        <div>
          <h1 class="dashboard-title">Task Workspace</h1>
          <p class="dashboard-subtitle">
            Track deliverables, update progress, and stay ahead of upcoming deadlines.
          </p>
        </div>
        <button
          type="button"
          class="btn btn-primary new-task-btn"
          (click)="openCreateModal()"
          data-testid="new-task-btn"
        >
          <svg viewBox="0 0 20 20" width="16" height="16" fill="currentColor" aria-hidden="true">
            <path
              fill-rule="evenodd"
              d="M10 3a1 1 0 011 1v5h5a1 1 0 110 2h-5v5a1 1 0 11-2 0v-5H4a1 1 0 110-2h5V4a1 1 0 011-1z"
              clip-rule="evenodd"
            />
          </svg>
          New Task
        </button>
      </section>

      <section class="kpi-grid" aria-label="Task summary metrics">
        <div class="kpi-card" data-testid="kpi-total">
          <span class="kpi-label">Total Tasks</span>
          <strong class="kpi-value">{{ taskService.totalCount() }}</strong>
        </div>
        <div class="kpi-card kpi-todo" data-testid="kpi-todo">
          <span class="kpi-label">Todo</span>
          <strong class="kpi-value">{{ taskService.todoCount() }}</strong>
        </div>
        <div class="kpi-card kpi-progress" data-testid="kpi-inprogress">
          <span class="kpi-label">InProgress</span>
          <strong class="kpi-value">{{ taskService.inProgressCount() }}</strong>
        </div>
        <div class="kpi-card kpi-done" data-testid="kpi-done">
          <span class="kpi-label">Done</span>
          <strong class="kpi-value">{{ taskService.doneCount() }}</strong>
        </div>
      </section>

      <nav class="filter-tabs" aria-label="Filter tasks by status">
        @for (tab of filterTabs; track tab.value) {
          <button
            type="button"
            class="filter-tab"
            [class.active]="taskService.activeFilter() === tab.value"
            [attr.data-testid]="'filter-' + tab.value"
            (click)="onSelectFilter(tab.value)"
          >
            {{ tab.label }}
          </button>
        }
      </nav>

      @if (taskService.error(); as errMsg) {
        <div class="alert-banner alert-error error-banner-bar" role="alert" data-testid="tasks-error">
          <span>{{ errMsg }}</span>
          <div class="error-actions">
            <button
              type="button"
              class="btn btn-secondary btn-xs"
              (click)="taskService.loadTasks()"
            >
              Retry
            </button>
            <button
              type="button"
              class="btn btn-secondary btn-xs"
              (click)="taskService.clearError()"
            >
              Dismiss
            </button>
          </div>
        </div>
      }

      @if (taskService.loading()) {
        <div class="state-box" data-testid="tasks-loading">
          <div class="spinner" aria-hidden="true"></div>
          <p class="state-title">Loading your tasks...</p>
        </div>
      } @else if (taskService.tasks().length === 0) {
        <div class="state-box empty-box" data-testid="tasks-empty">
          <h2 class="state-title">
            @if (taskService.activeFilter() === 'All') {
              No tasks yet
            } @else {
              No {{ taskService.activeFilter() }} tasks found
            }
          </h2>
          <p class="state-desc">
            @if (taskService.activeFilter() === 'All') {
              Create your first task to begin tracking deliverables and deadlines.
            } @else {
              Switch back to All tasks or create a new deliverable.
            }
          </p>
          <div class="empty-actions">
            @if (taskService.activeFilter() !== 'All') {
              <button
                type="button"
                class="btn btn-secondary"
                (click)="onSelectFilter('All')"
              >
                Show All Tasks
              </button>
            }
            <button type="button" class="btn btn-primary" (click)="openCreateModal()">
              Create Task
            </button>
          </div>
        </div>
      } @else {
        <div class="task-grid" data-testid="task-list">
          @for (item of taskService.tasks(); track item.id) {
            <app-task-card
              [task]="item"
              [busy]="isTaskBusy(item.id)"
              (editRequested)="openEditModal($event)"
              (statusChanged)="onQuickStatusChange($event)"
              (deleteConfirmed)="onDeleteTask($event)"
            />
          }
        </div>
      }

      @if (isModalOpen()) {
        <app-task-form-modal
          [editingTask]="editingTask()"
          [saving]="modalSaving()"
          [apiError]="modalApiError()"
          (saveSubmitted)="onSaveTask($event)"
          (cancelled)="closeModal()"
        />
      }
    </main>
  `,
  styles: `
    .dashboard-container {
      max-width: 1120px;
      margin: 0 auto;
      padding: 1.75rem 1.25rem 4rem;
    }

    .dashboard-hero {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      flex-wrap: wrap;
      margin-bottom: 1.5rem;
    }

    .dashboard-title {
      margin: 0 0 0.25rem;
      font-size: 1.65rem;
      font-weight: 800;
      letter-spacing: -0.02em;
    }

    .dashboard-subtitle {
      margin: 0;
      color: var(--text-secondary);
      font-size: 0.92rem;
    }

    .new-task-btn {
      padding: 0.6rem 1.15rem;
    }

    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 0.9rem;
      margin-bottom: 1.5rem;
    }

    @media (max-width: 768px) {
      .kpi-grid {
        grid-template-columns: repeat(2, 1fr);
      }
    }

    @media (max-width: 420px) {
      .kpi-grid {
        grid-template-columns: 1fr;
      }
    }

    .kpi-card {
      background-color: var(--bg-surface);
      border: 1px solid var(--border-color);
      border-left: 4px solid var(--brand-primary);
      border-radius: var(--radius-md);
      padding: 0.95rem 1.1rem;
      box-shadow: var(--shadow-sm);
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
    }

    .kpi-card.kpi-todo {
      border-left-color: #64748b;
    }

    .kpi-card.kpi-progress {
      border-left-color: #f59e0b;
    }

    .kpi-card.kpi-done {
      border-left-color: #16a34a;
    }

    .kpi-label {
      font-size: 0.78rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--text-secondary);
    }

    .kpi-value {
      font-size: 1.65rem;
      font-weight: 800;
      color: var(--text-primary);
      line-height: 1.15;
    }

    .filter-tabs {
      display: flex;
      align-items: center;
      gap: 0.45rem;
      flex-wrap: wrap;
      margin-bottom: 1.35rem;
      border-bottom: 1px solid var(--border-color);
      padding-bottom: 0.75rem;
    }

    .filter-tab {
      background-color: transparent;
      color: var(--text-secondary);
      border: 1px solid transparent;
      border-radius: 999px;
      padding: 0.42rem 0.95rem;
      font-size: 0.86rem;
      font-weight: 600;
      transition: all 0.15s ease;
    }

    .filter-tab:hover {
      background-color: var(--bg-subtle);
      color: var(--text-primary);
    }

    .filter-tab.active {
      background-color: var(--bg-nav);
      color: #ffffff;
    }

    .error-banner-bar {
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
    }

    .error-actions {
      display: flex;
      gap: 0.45rem;
    }

    .btn-xs {
      padding: 0.25rem 0.6rem;
      font-size: 0.78rem;
    }

    .state-box {
      background-color: var(--bg-surface);
      border: 1px dashed var(--border-strong);
      border-radius: var(--radius-lg);
      padding: 3rem 1.5rem;
      text-align: center;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 0.5rem;
    }

    .spinner {
      width: 28px;
      height: 28px;
      border: 3px solid var(--border-color);
      border-top-color: var(--brand-primary);
      border-radius: 50%;
      animation: spin 0.75s linear infinite;
    }

    @keyframes spin {
      to {
        transform: rotate(360deg);
      }
    }

    .state-title {
      margin: 0;
      font-size: 1.15rem;
      font-weight: 700;
      color: var(--text-primary);
    }

    .state-desc {
      margin: 0 0 0.75rem;
      font-size: 0.9rem;
      color: var(--text-secondary);
      max-width: 420px;
    }

    .empty-actions {
      display: flex;
      gap: 0.65rem;
      flex-wrap: wrap;
      justify-content: center;
    }

    .task-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
      gap: 1rem;
    }
  `,
})
export class TasksDashboardComponent implements OnInit {
  readonly taskService = inject(TaskService);
  private readonly authService = inject(AuthService);

  readonly filterTabs: readonly FilterTabOption[] = [
    { value: 'All', label: 'All' },
    { value: 'Todo', label: 'Todo' },
    { value: 'InProgress', label: 'InProgress' },
    { value: 'Done', label: 'Done' },
  ];

  readonly isModalOpen = signal<boolean>(false);
  readonly editingTask = signal<TaskItemDto | null>(null);
  readonly modalSaving = signal<boolean>(false);
  readonly modalApiError = signal<string | null>(null);
  private readonly busyIds = signal<ReadonlySet<string>>(new Set());

  ngOnInit(): void {
    if (!this.authService.currentUser()) {
      this.authService.fetchCurrentUser().subscribe({
        error: () => {
          // Handled by authInterceptor on 401
        },
      });
    }
    this.taskService.resetState();
    this.taskService.loadTasks('All');
  }

  onSelectFilter(filter: TaskFilter): void {
    this.taskService.loadTasks(filter);
  }

  openCreateModal(): void {
    this.editingTask.set(null);
    this.modalApiError.set(null);
    this.isModalOpen.set(true);
  }

  openEditModal(task: TaskItemDto): void {
    this.editingTask.set(task);
    this.modalApiError.set(null);
    this.isModalOpen.set(true);
  }

  closeModal(): void {
    if (this.modalSaving()) {
      return;
    }
    this.isModalOpen.set(false);
    this.editingTask.set(null);
    this.modalApiError.set(null);
  }

  onSaveTask(payload: UpsertTaskRequestDto): void {
    this.modalSaving.set(true);
    this.modalApiError.set(null);

    const target = this.editingTask();
    const request$ = target
      ? this.taskService.updateTask(target.id, payload)
      : this.taskService.createTask(payload);

    request$.subscribe({
      next: () => {
        this.modalSaving.set(false);
        this.isModalOpen.set(false);
        this.editingTask.set(null);
      },
      error: (err: unknown) => {
        this.modalSaving.set(false);
        this.modalApiError.set(
          extractApiErrorMessage(err, 'Unable to save task. Please check your inputs.'),
        );
      },
    });
  }

  onQuickStatusChange(event: { task: TaskItemDto; newStatus: TaskStatus }): void {
    const { task, newStatus } = event;
    this.markBusy(task.id, true);

    this.taskService
      .updateTask(task.id, {
        title: task.title,
        description: task.description ?? '',
        status: newStatus,
        dueDate: task.dueDate,
      })
      .subscribe({
        next: () => {
          this.markBusy(task.id, false);
        },
        error: (err: unknown) => {
          this.markBusy(task.id, false);
          this.taskService.setActionError(err, 'Failed to update task status.');
        },
      });
  }

  onDeleteTask(task: TaskItemDto): void {
    this.markBusy(task.id, true);

    this.taskService.deleteTask(task.id).subscribe({
      next: () => {
        this.markBusy(task.id, false);
      },
      error: (err: unknown) => {
        this.markBusy(task.id, false);
        this.taskService.setActionError(err, 'Failed to delete task.');
      },
    });
  }

  isTaskBusy(id: string): boolean {
    return this.busyIds().has(id);
  }

  private markBusy(id: string, busy: boolean): void {
    const next = new Set(this.busyIds());
    if (busy) {
      next.add(id);
    } else {
      next.delete(id);
    }
    this.busyIds.set(next);
  }
}
