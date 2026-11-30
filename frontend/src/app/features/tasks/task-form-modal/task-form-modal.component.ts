import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { TaskItemDto, TaskStatus, UpsertTaskRequestDto } from '../../../core/models/api.models';

function trimmedTitleValidator(maxLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = typeof control.value === 'string' ? control.value : '';
    const trimmed = raw.trim();
    if (trimmed.length === 0) {
      return { required: true };
    }
    if (trimmed.length > maxLength) {
      return { maxlength: { requiredLength: maxLength, actualLength: trimmed.length } };
    }
    return null;
  };
}

function isoDateValidator(): ValidatorFn {
  const isoPattern = /^\d{4}-\d{2}-\d{2}$/;
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = typeof control.value === 'string' ? control.value.trim() : '';
    if (!raw) {
      return { required: true };
    }
    if (!isoPattern.test(raw)) {
      return { invalidDate: true };
    }
    return null;
  };
}

function getTodayIsoDate(): string {
  const now = new Date();
  const yyyy = now.getFullYear();
  const mm = String(now.getMonth() + 1).padStart(2, '0');
  const dd = String(now.getDate()).padStart(2, '0');
  return `${yyyy}-${mm}-${dd}`;
}

@Component({
  selector: 'app-task-form-modal',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="modal-backdrop" (click)="onBackdropClick($event)">
      <div
        class="modal-dialog"
        role="dialog"
        aria-modal="true"
        [attr.aria-labelledby]="'task-modal-heading'"
      >
        <div class="modal-header">
          <h2 id="task-modal-heading" class="modal-title">
            {{ editingTask() ? 'Edit Task' : 'Create New Task' }}
          </h2>
          <button
            type="button"
            class="close-btn"
            aria-label="Close modal"
            [disabled]="saving()"
            (click)="cancelled.emit()"
          >
            ✕
          </button>
        </div>

        <form
          [formGroup]="taskForm"
          (ngSubmit)="onSubmit()"
          data-testid="task-form"
          novalidate
        >
          @if (getFormErrorSummary(); as errorMessage) {
            <div class="alert-banner alert-error" role="alert" data-testid="task-form-error">
              <span>{{ errorMessage }}</span>
            </div>
          }

          <div class="form-group">
            <label class="form-label" for="task-title">Title *</label>
            <input
              id="task-title"
              type="text"
              class="form-control"
              [class.invalid]="showControlError('title')"
              formControlName="title"
              placeholder="e.g., Prepare architecture walkthrough"
              data-testid="task-title-input"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="task-description">Description</label>
            <textarea
              id="task-description"
              rows="3"
              class="form-control textarea-control"
              [class.invalid]="showControlError('description')"
              formControlName="description"
              placeholder="Add key acceptance criteria or implementation notes (optional)"
              data-testid="task-description-input"
            ></textarea>
          </div>

          <div class="form-row">
            <div class="form-group">
              <label class="form-label" for="task-status">Status *</label>
              <select
                id="task-status"
                class="form-control"
                formControlName="status"
                data-testid="task-status-select"
              >
                <option value="Todo">Todo</option>
                <option value="InProgress">InProgress</option>
                <option value="Done">Done</option>
              </select>
            </div>

            <div class="form-group">
              <label class="form-label" for="task-duedate">Due Date *</label>
              <input
                id="task-duedate"
                type="date"
                class="form-control"
                [class.invalid]="showControlError('dueDate')"
                formControlName="dueDate"
                data-testid="task-duedate-input"
              />
            </div>
          </div>

          <div class="modal-actions">
            <button
              type="button"
              class="btn btn-secondary"
              [disabled]="saving()"
              (click)="cancelled.emit()"
              data-testid="task-cancel-btn"
            >
              Cancel
            </button>
            <button
              type="submit"
              class="btn btn-primary"
              [disabled]="saving()"
              data-testid="task-save-btn"
            >
              {{ saving() ? 'Saving...' : editingTask() ? 'Save Changes' : 'Create Task' }}
            </button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: `
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background-color: rgba(15, 23, 42, 0.55);
      backdrop-filter: blur(2px);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 1rem;
      z-index: 1000;
    }

    .modal-dialog {
      width: 100%;
      max-width: 520px;
      background-color: var(--bg-surface);
      border-radius: var(--radius-lg);
      box-shadow: var(--shadow-lg);
      border: 1px solid var(--border-color);
      padding: 1.5rem;
      max-height: 92vh;
      overflow-y: auto;
    }

    .modal-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 1.15rem;
    }

    .modal-title {
      margin: 0;
      font-size: 1.25rem;
      font-weight: 700;
    }

    .close-btn {
      background: transparent;
      border: none;
      font-size: 1.1rem;
      color: var(--text-muted);
      padding: 0.25rem 0.45rem;
      border-radius: var(--radius-sm);
    }

    .close-btn:hover {
      background-color: var(--bg-subtle);
      color: var(--text-primary);
    }

    .textarea-control {
      resize: vertical;
      min-height: 84px;
    }

    .form-row {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.9rem;
    }

    @media (max-width: 520px) {
      .form-row {
        grid-template-columns: 1fr;
        gap: 0;
      }
    }

    .modal-actions {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: 0.65rem;
      margin-top: 0.5rem;
      padding-top: 1rem;
      border-top: 1px solid var(--border-color);
    }
  `,
})
export class TaskFormModalComponent implements OnInit {
  private readonly fb = inject(FormBuilder);

  readonly editingTask = input<TaskItemDto | null>(null);
  readonly saving = input<boolean>(false);
  readonly apiError = input<string | null>(null);

  readonly saveSubmitted = output<UpsertTaskRequestDto>();
  readonly cancelled = output<void>();

  readonly submitted = signal<boolean>(false);

  readonly taskForm = this.fb.nonNullable.group({
    title: ['', [trimmedTitleValidator(150)]],
    description: ['', [Validators.maxLength(1000)]],
    status: ['Todo' as TaskStatus, [Validators.required]],
    dueDate: [getTodayIsoDate(), [isoDateValidator()]],
  });

  ngOnInit(): void {
    const existing = this.editingTask();
    if (existing) {
      this.taskForm.setValue({
        title: existing.title,
        description: existing.description ?? '',
        status: existing.status,
        dueDate: existing.dueDate,
      });
    }
  }

  showControlError(controlName: 'title' | 'description' | 'dueDate'): boolean {
    const control = this.taskForm.controls[controlName];
    return control.invalid && (control.touched || this.submitted());
  }

  getFormErrorSummary(): string | null {
    const externalError = this.apiError();
    if (externalError) {
      return externalError;
    }

    const messages: string[] = [];
    const { title, description, dueDate } = this.taskForm.controls;

    if (title.invalid && (title.touched || this.submitted())) {
      if (title.hasError('required')) {
        messages.push('Title is required.');
      } else if (title.hasError('maxlength')) {
        messages.push('Title must not exceed 150 characters.');
      }
    }

    if (description.invalid && (description.touched || this.submitted())) {
      messages.push('Description must not exceed 1000 characters.');
    }

    if (dueDate.invalid && (dueDate.touched || this.submitted())) {
      messages.push('A valid due date (YYYY-MM-DD) is required.');
    }

    return messages.length > 0 ? messages.join(' ') : null;
  }

  onBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget && !this.saving()) {
      this.cancelled.emit();
    }
  }

  onSubmit(): void {
    this.submitted.set(true);

    if (this.taskForm.invalid) {
      this.taskForm.markAllAsTouched();
      return;
    }

    const raw = this.taskForm.getRawValue();
    this.saveSubmitted.emit({
      title: raw.title.trim(),
      description: raw.description.trim(),
      status: raw.status,
      dueDate: raw.dueDate.trim(),
    });
  }
}
