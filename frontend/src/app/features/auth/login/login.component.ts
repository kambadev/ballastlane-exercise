import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { extractApiErrorMessage } from '../../../core/utils/api-error.util';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="auth-page">
      <div class="auth-card">
        <div class="auth-header">
          <h1 class="auth-title">Welcome back</h1>
          <p class="auth-subtitle">Sign in to manage your personal deliverables and deadlines.</p>
        </div>

        <div class="demo-callout">
          <div class="demo-info">
            <span class="demo-badge">Quick Review</span>
            <p class="demo-desc">Explore immediately with the pre-seeded engineering workspace.</p>
          </div>
          <button
            type="button"
            class="btn btn-demo w-full"
            data-testid="fill-demo-btn"
            (click)="fillDemoCredentials()"
          >
            Use Demo Account (demo&#64;ballastlane.com)
          </button>
        </div>

        @if (apiError(); as errorMsg) {
          <div class="alert-banner alert-error" role="alert" data-testid="auth-error">
            <span>{{ errorMsg }}</span>
          </div>
        }

        <form [formGroup]="loginForm" (ngSubmit)="onSubmit()" novalidate>
          <div class="form-group">
            <label class="form-label" for="login-email">Email address</label>
            <input
              id="login-email"
              type="email"
              class="form-control"
              [class.invalid]="showError('email')"
              formControlName="email"
              placeholder="alex@company.com"
              autocomplete="email"
              data-testid="login-email"
            />
            @if (showError('email')) {
              <span class="field-error" data-testid="login-email-error">
                @if (loginForm.controls.email.hasError('required')) {
                  Email address is required.
                } @else {
                  Please enter a valid email address.
                }
              </span>
            }
          </div>

          <div class="form-group">
            <label class="form-label" for="login-password">Password</label>
            <input
              id="login-password"
              type="password"
              class="form-control"
              [class.invalid]="showError('password')"
              formControlName="password"
              placeholder="Enter your password"
              autocomplete="current-password"
              data-testid="login-password"
            />
            @if (showError('password')) {
              <span class="field-error" data-testid="login-password-error">
                Password is required.
              </span>
            }
          </div>

          <button
            type="submit"
            class="btn btn-primary w-full submit-btn"
            [disabled]="submitting()"
            data-testid="login-submit"
          >
            {{ submitting() ? 'Signing in...' : 'Sign In' }}
          </button>
        </form>

        <p class="auth-footer">
          Don't have an account yet?
          <a routerLink="/register" data-testid="go-to-register">Create an account</a>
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

    .demo-callout {
      background-color: #f8fafc;
      border: 1px dashed #94a3b8;
      border-radius: var(--radius-md);
      padding: 0.9rem;
      margin-bottom: 1.35rem;
    }

    .demo-info {
      margin-bottom: 0.65rem;
    }

    .demo-badge {
      display: inline-block;
      font-size: 0.72rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: #0369a1;
      background-color: var(--brand-soft);
      padding: 0.15rem 0.5rem;
      border-radius: 999px;
      margin-bottom: 0.3rem;
    }

    .demo-desc {
      margin: 0;
      font-size: 0.82rem;
      color: var(--text-secondary);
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
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly submitting = signal<boolean>(false);
  readonly submitted = signal<boolean>(false);
  readonly apiError = signal<string | null>(null);

  readonly loginForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(255)]],
    password: ['', [Validators.required]],
  });

  fillDemoCredentials(): void {
    this.apiError.set(null);
    this.submitted.set(false);
    this.loginForm.setValue({
      email: 'demo@ballastlane.com',
      password: 'DemoPass123!',
    });
    this.loginForm.markAsUntouched();
  }

  showError(controlName: 'email' | 'password'): boolean {
    const control = this.loginForm.controls[controlName];
    return control.invalid && (control.touched || this.submitted());
  }

  onSubmit(): void {
    this.submitted.set(true);
    this.apiError.set(null);

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    const { email, password } = this.loginForm.getRawValue();
    this.submitting.set(true);

    this.authService
      .login({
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
            extractApiErrorMessage(err, 'Unable to sign in with the provided credentials.'),
          );
        },
      });
  }
}
