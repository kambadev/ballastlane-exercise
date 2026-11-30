import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  signal,
} from '@angular/core';
import { TaskItemDto, TaskStatus } from '../../../core/models/api.models';

@Component({
  selector: 'app-task-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article
      class="task-card"
      [class.task-done]="task().status === 'Done'"
      [attr.data-task-id]="task().id"
      data-testid="task-card"
    >
      <div class="card-top">
        <span
          class="status-badge"
          [class.status-todo]="task().status === 'Todo'"
          [class.status-inprogress]="task().status === 'InProgress'"
          [class.status-done]="task().status === 'Done'"
          data-testid="task-card-status"
        >
          {{ task().status }}
        </span>

        <span
          class="due-date"
          [class.overdue]="isOverdue()"
          data-testid="task-card-duedate"
        >
          <svg viewBox="0 0 20 20" width="14" height="14" fill="currentColor" aria-hidden="true">
            <path
              fill-rule="evenodd"
              d="M6 2a1 1 0 00-1 1v1H4a2 2 0 00-2 2v10a2 2 0 002 2h12a2 2 0 002-2V6a2 2 0 00-2-2h-1V3a1 1 0 10-2 0v1H7V3a1 1 0 00-1-1zm0 5a1 1 0 000 2h8a1 1 0 100-2H6z"
              clip-rule="evenodd"
            />
          </svg>
          Due {{ task().dueDate }}
          @if (isOverdue()) {
            <span class="overdue-pill">Overdue</span>
          }
        </span>
      </div>

      <h3 class="card-title" data-testid="task-card-title">{{ task().title }}</h3>

      @if (task().description) {
        <p class="card-description" data-testid="task-card-description">
          {{ task().description }}
        </p>
      } @else {
        <p class="card-description muted" data-testid="task-card-description">
          No description provided.
        </p>
      }

      <div class="card-footer">
        <div class="quick-status-wrap">
          <label class="sr-only" [attr.for]="'quick-status-' + task().id">Quick status</label>
          <select
            [id]="'quick-status-' + task().id"
            class="quick-status-select"
            [value]="task().status"
            [disabled]="busy()"
            (change)="onQuickStatusChange($event)"
            data-testid="task-quick-status"
          >
            <option value="Todo">Todo</option>
            <option value="InProgress">InProgress</option>
            <option value="Done">Done</option>
          </select>
        </div>

        <div class="card-actions">
          @if (!confirmingDelete()) {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="editRequested.emit(task())"
              data-testid="task-edit-btn"
            >
              Edit
            </button>
            <button
              type="button"
              class="btn btn-danger-outline btn-sm"
              [disabled]="busy()"
              (click)="confirmingDelete.set(true)"
              data-testid="task-delete-btn"
            >
              Delete
            </button>
          } @else {
            <span class="confirm-prompt">Delete?</span>
            <button
              type="button"
              class="btn btn-danger btn-sm"
              [disabled]="busy()"
              (click)="onConfirmDelete()"
              data-testid="task-confirm-delete-btn"
            >
              Confirm
            </button>
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="confirmingDelete.set(false)"
              data-testid="task-cancel-delete-btn"
            >
              Cancel
            </button>
          }
        </div>
      </div>
    </article>
  `,
  styles: `
    .task-card {
      background-color: var(--bg-surface);
      border: 1px solid var(--border-color);
      border-radius: var(--radius-md);
      padding: 1.15rem 1.25rem;
      box-shadow: var(--shadow-sm);
      display: flex;
      flex-direction: column;
      gap: 0.65rem;
      transition:
        box-shadow 0.15s ease,
        border-color 0.15s ease;
    }

    .task-card:hover {
      box-shadow: var(--shadow-md);
      border-color: var(--border-strong);
    }

    .task-card.task-done {
      background-color: #fcfdfd;
    }

    .card-top {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.5rem;
      flex-wrap: wrap;
    }

    .status-badge {
      display: inline-flex;
      align-items: center;
      padding: 0.2rem 0.6rem;
      border-radius: 999px;
      font-size: 0.76rem;
      font-weight: 700;
      border: 1px solid transparent;
    }

    .status-todo {
      background-color: var(--status-todo-bg);
      color: var(--status-todo-text);
      border-color: var(--status-todo-border);
    }

    .status-inprogress {
      background-color: var(--status-progress-bg);
      color: var(--status-progress-text);
      border-color: var(--status-progress-border);
    }

    .status-done {
      background-color: var(--status-done-bg);
      color: var(--status-done-text);
      border-color: var(--status-done-border);
    }

    .due-date {
      display: inline-flex;
      align-items: center;
      gap: 0.35rem;
      font-size: 0.8rem;
      color: var(--text-secondary);
      font-weight: 500;
    }

    .due-date.overdue {
      color: var(--danger);
      font-weight: 600;
    }

    .overdue-pill {
      background-color: var(--danger-bg);
      color: var(--danger);
      border: 1px solid var(--danger-border);
      font-size: 0.7rem;
      padding: 0.05rem 0.4rem;
      border-radius: 999px;
    }

    .card-title {
      margin: 0;
      font-size: 1.05rem;
      font-weight: 700;
      color: var(--text-primary);
      word-break: break-word;
    }

    .task-done .card-title {
      color: var(--text-secondary);
      text-decoration: line-through;
    }

    .card-description {
      margin: 0;
      font-size: 0.88rem;
      color: var(--text-secondary);
      white-space: pre-line;
      word-break: break-word;
      flex: 1;
    }

    .card-description.muted {
      color: var(--text-muted);
      font-style: italic;
    }

    .card-footer {
      margin-top: 0.4rem;
      padding-top: 0.8rem;
      border-top: 1px solid var(--border-color);
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.65rem;
      flex-wrap: wrap;
    }

    .quick-status-select {
      padding: 0.35rem 0.6rem;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      background-color: var(--bg-subtle);
      color: var(--text-primary);
      font-size: 0.82rem;
      font-weight: 600;
    }

    .card-actions {
      display: flex;
      align-items: center;
      gap: 0.45rem;
      flex-wrap: wrap;
    }

    .confirm-prompt {
      font-size: 0.8rem;
      font-weight: 700;
      color: var(--danger);
    }

    .btn-sm {
      padding: 0.35rem 0.68rem;
      font-size: 0.8rem;
    }

    .sr-only {
      position: absolute;
      width: 1px;
      height: 1px;
      padding: 0;
      margin: -1px;
      overflow: hidden;
      clip: rect(0, 0, 0, 0);
      white-space: nowrap;
      border: 0;
    }
  `,
})
export class TaskCardComponent {
  readonly task = input.required<TaskItemDto>();
  readonly busy = input<boolean>(false);

  readonly editRequested = output<TaskItemDto>();
  readonly statusChanged = output<{ task: TaskItemDto; newStatus: TaskStatus }>();
  readonly deleteConfirmed = output<TaskItemDto>();

  readonly confirmingDelete = signal<boolean>(false);

  readonly isOverdue = computed(() => {
    const item = this.task();
    if (item.status === 'Done') {
      return false;
    }
    const now = new Date();
    const yyyy = now.getFullYear();
    const mm = String(now.getMonth() + 1).padStart(2, '0');
    const dd = String(now.getDate()).padStart(2, '0');
    const todayIso = `${yyyy}-${mm}-${dd}`;
    return item.dueDate < todayIso;
  });

  onQuickStatusChange(event: Event): void {
    const select = event.target as HTMLSelectElement;
    const newStatus = select.value as TaskStatus;
    const current = this.task();
    if (newStatus && newStatus !== current.status) {
      this.statusChanged.emit({ task: current, newStatus });
    }
  }

  onConfirmDelete(): void {
    this.confirmingDelete.set(false);
    this.deleteConfirmed.emit(this.task());
  }
}
