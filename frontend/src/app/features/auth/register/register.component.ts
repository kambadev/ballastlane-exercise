import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { extractApiErrorMessage } from '../../../core/utils/api-error.util';

function trimmedLengthValidator(min: number, max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = typeof control.value === 'string' ? control.value : '';
    const trimmed = raw.trim();
    if (trimmed.length === 0) {
      return { required: true };
    }
    if (trimmed.length < min) {
      return { minlength: { requiredLength: min, actualLength: trimmed.length } };
    }
    if (trimmed.length > max) {
      return { maxlength: { requiredLength: max, actualLength: trimmed.length } };
    }
    return null;
  };
}

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="auth-page">
      <div class="auth-card">
        <div class="auth-header">
          <h1 class="auth-title">Create your account</h1>
          <p class="auth-subtitle">Start organizing tasks and tracking deadlines in seconds.</p>
        </div>

        @if (apiError(); as errorMsg) {
          <div class="alert-banner alert-error" role="alert" data-testid="auth-error">
            <span>{{ errorMsg }}</span>
          </div>
        }

        <form [formGroup]="registerForm" (ngSubmit)="onSubmit()" novalidate>
          <div class="form-group">
            <label class="form-label" for="register-fullname">Full name</label>
            <input
              id="register-fullname"
              type="text"
              class="form-control"
              [class.invalid]="showError('fullName')"
              formControlName="fullName"
              placeholder="Jordan Lee"
              autocomplete="name"
              data-testid="register-fullname"
            />
            @if (showError('fullName')) {
              <span class="field-error" data-testid="register-fullname-error">
                @if (registerForm.controls.fullName.hasError('required')) {
                  Full name is required.
                } @else if (registerForm.controls.fullName.hasError('minlength')) {
                  Full name must be at least 2 characters.
                } @else {
                  Full name must not exceed 100 characters.
                }
              </span>
            }
          </div>

          <div class="form-group">
            <label class="form-label" for="register-email">Email address</label>
            <input
              id="register-email"
              type="email"
              class="form-control"
              [class.invalid]="showError('email')"
              formControlName="email"
              placeholder="jordan@example.com"
              autocomplete="email"
              data-testid="register-email"
            />
            @if (showError('email')) {
              <span class="field-error" data-testid="register-email-error">
                @if (registerForm.controls.email.hasError('required')) {
                  Email address is required.
                } @else {
                  Please enter a valid email address.
                }
              </span>
            }
          </div>

          <div class="form-group">
            <label class="form-label" for="register-password">Password</label>
            <input
              id="register-password"
              type="password"
              class="form-control"
              [class.invalid]="showError('password')"
              formControlName="password"
              placeholder="At least 8 characters"
              autocomplete="new-password"
              data-testid="register-password"
            />
            @if (showError('password')) {
              <span class="field-error" data-testid="register-password-error">
                @if (registerForm.controls.password.hasError('required')) {
                  Password is required.
                } @else if (registerForm.controls.password.hasError('minlength')) {
                  Password must be at least 8 characters long.
                } @else {
                  Password must not exceed 128 characters.
                }
              </span>
            }
          </div>

          <button
            type="submit"
            class="btn btn-primary w-full submit-btn"
            [disabled]="submitting()"
            data-testid="register-submit"
          >
            {{ submitting() ? 'Creating account...' : 'Create Account' }}
          </button>
        </form>

        <p class="auth-footer">
          Already have an account?
          <a routerLink="/login" data-testid="go-to-login">Sign in instead</a>
        </p>
      </div>
    </section>
  `,
  styles: `
    .auth-page {
      display: flex;
      justify-content: center;
      align-items: flex-start;
      padding: 2.5rem 1rem 4rem;
    }

    .auth-card {
      width: 100%;
      max-width: 440px;
      background-color: var(--bg-surface);
      border: 1px solid var(--border-color);
      border-radius: var(--radius-lg);
      box-shadow: var(--shadow-md);
      padding: 2rem;
    }

    .auth-header {
      margin-bottom: 1.35rem;
    }

    .auth-title {
      margin: 0 0 0.35rem;
      font-size: 1.5rem;
      font-weight: 700;
      letter-spacing: -0.02em;
    }

    .auth-subtitle {
      margin: 0;
      color: var(--text-secondary);
      font-size: 0.9rem;
    }

    .w-full {
      width: 100%;
    }

    .submit-btn {
      margin-top: 0.35rem;
      padding: 0.65rem 1rem;
    }

    .auth-footer {
      margin: 1.35rem 0 0;
      padding-top: 1.15rem;
      border-top: 1px solid var(--border-color);
      text-align: center;
      font-size: 0.88rem;
      color: var(--text-secondary);
    }

    .auth-footer a {
      font-weight: 600;
      margin-left: 0.25rem;
    }
  `,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly submitting = signal<boolean>(false);
  readonly submitted = signal<boolean>(false);
  readonly apiError = signal<string | null>(null);

  readonly registerForm = this.fb.nonNullable.group({
    fullName: ['', [trimmedLengthValidator(2, 100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(255)]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
  });

  showError(controlName: 'fullName' | 'email' | 'password'): boolean {
    const control = this.registerForm.controls[controlName];
    return control.invalid && (control.touched || this.submitted());
  }

  onSubmit(): void {
    this.submitted.set(true);
    this.apiError.set(null);

    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    const { fullName, email, password } = this.registerForm.getRawValue();
    this.submitting.set(true);

    this.authService
      .register({
        fullName: fullName.trim(),
        email: email.trim(),
        password,
      })
      .subscribe({
        next: () => {
          this.submitting.set(false);
          void this.router.navigate(['/tasks']);
        },
        error: (err: unknown) => {
          this.submitting.set(false);
          this.apiError.set(
            extractApiErrorMessage(err, 'Registration failed. Please verify your details.'),
          );
        },
      });
  }
}
