import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { PublicStatsService } from '../../core/services/public-stats.service';
import { TaskService } from '../../core/services/task.service';

@Component({
  selector: 'app-navbar',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="site-header">
      <div class="nav-container">
        <a
          [routerLink]="authService.isAuthenticated() ? '/tasks' : '/login'"
          class="brand-link"
        >
          <span class="brand-logo" aria-hidden="true">
            <svg viewBox="0 0 24 24" width="20" height="20" fill="none">
              <path
                d="M5 12.5l4.5 4.5L19 7.5"
                stroke="currentColor"
                stroke-width="2.5"
                stroke-linecap="round"
                stroke-linejoin="round"
              />
            </svg>
          </span>
          <span class="brand-text">Ballast Lane Tasks</span>
        </a>

        <div class="nav-actions">
          @if (authService.isAuthenticated()) {
            <span class="user-chip" data-testid="user-greeting">
              <svg viewBox="0 0 20 20" width="16" height="16" fill="currentColor" aria-hidden="true">
                <path
                  d="M10 10a4 4 0 100-8 4 4 0 000 8zm-7 8a7 7 0 1114 0H3z"
                />
              </svg>
              {{ authService.currentUser()?.fullName || 'Workspace Member' }}
            </span>
            <button
              type="button"
              class="btn-nav-logout"
              data-testid="logout-btn"
              (click)="onLogout()"
            >
              Sign Out
            </button>
          } @else {
            <a routerLink="/login" class="nav-link">Sign In</a>
            <a routerLink="/register" class="nav-cta">Create Account</a>
          }
        </div>
      </div>

      <div class="stats-bar" data-testid="public-stats-banner">
        <div class="stats-inner">
          @if (publicStats.stats(); as metrics) {
            <span class="status-indicator online">
              <span class="dot"></span>
              Platform Live
            </span>
            <div class="stats-metrics">
              <span class="metric-pill" data-testid="public-stats-users">
                <strong>{{ metrics.totalUsers }}</strong>
                {{ metrics.totalUsers === 1 ? 'User' : 'Users' }}
              </span>
              <span class="metric-divider" aria-hidden="true">•</span>
              <span class="metric-pill" data-testid="public-stats-tasks">
                <strong>{{ metrics.totalTasks }}</strong> Total
                {{ metrics.totalTasks === 1 ? 'Task' : 'Tasks' }}
              </span>
              <span class="metric-divider" aria-hidden="true">•</span>
              <span class="metric-pill" data-testid="public-stats-completed">
                <strong>{{ metrics.completedTasks }}</strong> Completed
              </span>
            </div>
          } @else if (publicStats.offline()) {
            <span class="status-indicator offline">
              <span class="dot"></span>
              Platform Metrics Unavailable — Waiting for API connection
            </span>
          } @else {
            <span class="status-indicator syncing">
              <span class="dot"></span>
              Loading live platform metrics...
            </span>
          }
        </div>
      </div>
    </header>
  `,
  styles: `
    .site-header {
      background-color: var(--bg-nav);
      color: var(--text-inverse);
      border-bottom: 1px solid #1e293b;
    }

    .nav-container {
      max-width: 1120px;
      margin: 0 auto;
      padding: 0.8rem 1.25rem;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 1rem;
      flex-wrap: wrap;
    }

    .brand-link {
      display: inline-flex;
      align-items: center;
      gap: 0.6rem;
      color: #ffffff;
      font-weight: 700;
      font-size: 1.05rem;
      letter-spacing: -0.01em;
      text-decoration: none;
    }

    .brand-link:hover {
      text-decoration: none;
      opacity: 0.92;
    }

    .brand-logo {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 30px;
      height: 30px;
      border-radius: 8px;
      background: linear-gradient(135deg, #0284c7, #38bdf8);
      color: #ffffff;
    }

    .nav-actions {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      flex-wrap: wrap;
    }

    .user-chip {
      display: inline-flex;
      align-items: center;
      gap: 0.45rem;
      font-size: 0.875rem;
      font-weight: 500;
      color: #e2e8f0;
      background-color: rgba(255, 255, 255, 0.08);
      padding: 0.35rem 0.75rem;
      border-radius: 999px;
    }

    .btn-nav-logout {
      background-color: transparent;
      color: #f8fafc;
      border: 1px solid rgba(255, 255, 255, 0.25);
      border-radius: var(--radius-sm);
      padding: 0.38rem 0.8rem;
      font-size: 0.85rem;
      font-weight: 600;
      transition: background-color 0.15s ease;
    }

    .btn-nav-logout:hover {
      background-color: rgba(255, 255, 255, 0.12);
    }

    .nav-link {
      color: #cbd5e1;
      font-size: 0.875rem;
      font-weight: 500;
      padding: 0.35rem 0.5rem;
    }

    .nav-link:hover {
      color: #ffffff;
      text-decoration: none;
    }

    .nav-cta {
      background-color: var(--brand-primary);
      color: #ffffff;
      font-size: 0.85rem;
      font-weight: 600;
      padding: 0.4rem 0.85rem;
      border-radius: var(--radius-sm);
    }

    .nav-cta:hover {
      background-color: var(--brand-primary-hover);
      text-decoration: none;
    }

    .stats-bar {
      background-color: #1e293b;
      border-top: 1px solid rgba(255, 255, 255, 0.06);
      font-size: 0.8rem;
      color: #cbd5e1;
    }

    .stats-inner {
      max-width: 1120px;
      margin: 0 auto;
      padding: 0.45rem 1.25rem;
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 0.75rem;
      flex-wrap: wrap;
    }

    .status-indicator {
      display: inline-flex;
      align-items: center;
      gap: 0.45rem;
      font-weight: 600;
    }

    .dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      display: inline-block;
    }

    .status-indicator.online {
      color: #4ade80;
    }

    .status-indicator.online .dot {
      background-color: #4ade80;
      box-shadow: 0 0 0 3px rgba(74, 222, 128, 0.2);
    }

    .status-indicator.offline {
      color: #fbbf24;
    }

    .status-indicator.offline .dot {
      background-color: #fbbf24;
    }

    .status-indicator.syncing {
      color: #94a3b8;
    }

    .status-indicator.syncing .dot {
      background-color: #38bdf8;
    }

    .stats-metrics {
      display: flex;
      align-items: center;
      gap: 0.55rem;
      flex-wrap: wrap;
    }

    .metric-pill strong {
      color: #ffffff;
      font-weight: 700;
    }

    .metric-divider {
      color: #64748b;
    }
  `,
})
export class NavbarComponent implements OnInit {
  readonly authService = inject(AuthService);
  readonly publicStats = inject(PublicStatsService);
  private readonly taskService = inject(TaskService);

  ngOnInit(): void {
    this.publicStats.refresh();
  }

  onLogout(): void {
    this.taskService.resetState();
    this.authService.logout();
  }
}
