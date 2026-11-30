import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';
import { authInterceptor } from './core/interceptors/auth.interceptor';
import { LoginComponent } from './features/auth/login/login.component';
import { TaskCardComponent } from './features/tasks/task-card/task-card.component';
import { TaskFormModalComponent } from './features/tasks/task-form-modal/task-form-modal.component';
import { TaskItemDto } from './core/models/api.models';

describe('Ballast Lane Frontend Suite', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('renders App shell and populates public stats banner from GET /api/tasks/public-stats', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    const httpMock = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const statsReq = httpMock.expectOne('http://localhost:5000/api/tasks/public-stats');
    expect(statsReq.request.method).toBe('GET');
    statsReq.flush({
      totalUsers: 2,
      totalTasks: 5,
      completedTasks: 3,
      serverTimeUtc: '2026-11-30T19:00:00Z',
    });

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const banner = el.querySelector('[data-testid="public-stats-banner"]');
    expect(banner?.textContent).toContain('5 Total Tasks');
    expect(banner?.textContent).toContain('3 Completed');
    httpMock.verify();
  });

  it('populates demo account credentials when clicking Use Demo Account button', async () => {
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const demoBtn = el.querySelector('[data-testid="fill-demo-btn"]') as HTMLButtonElement;
    demoBtn.click();
    fixture.detectChanges();

    const emailInput = el.querySelector('[data-testid="login-email"]') as HTMLInputElement;
    const passwordInput = el.querySelector('[data-testid="login-password"]') as HTMLInputElement;

    expect(emailInput.value).toBe('demo@ballastlane.com');
    expect(passwordInput.value).toBe('DemoPass123!');
  });

  it('attaches Authorization Bearer header via authInterceptor and clears session on 401', async () => {
    localStorage.setItem('bl_auth_token', 'test-jwt-token');

    await TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);

    let caughtStatus = 0;
    http.get('http://localhost:5000/api/tasks').subscribe({
      error: (err) => {
        caughtStatus = err.status;
      },
    });

    const req = httpMock.expectOne('http://localhost:5000/api/tasks');
    expect(req.request.headers.get('Authorization')).toBe('Bearer test-jwt-token');

    req.flush({ code: 'UNAUTHORIZED', message: 'Expired token' }, { status: 401, statusText: 'Unauthorized' });
    await new Promise((resolve) => setTimeout(resolve, 10));

    expect(caughtStatus).toBe(401);
    expect(localStorage.getItem('bl_auth_token')).toBeNull();
    expect(router.url).toBe('/login');
    httpMock.verify();
  });

  it('shows task-form-error when submitting empty task form', async () => {
    await TestBed.configureTestingModule({
      imports: [TaskFormModalComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(TaskFormModalComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const saveBtn = el.querySelector('[data-testid="task-save-btn"]') as HTMLButtonElement;
    saveBtn.click();
    fixture.detectChanges();

    const errorBanner = el.querySelector('[data-testid="task-form-error"]');
    expect(errorBanner?.textContent).toContain('Title is required.');
  });

  it('supports 2-step inline delete confirmation without window.confirm()', async () => {
    await TestBed.configureTestingModule({
      imports: [TaskCardComponent],
    }).compileComponents();

    const sampleTask: TaskItemDto = {
      id: '7c9e6679-7425-40de-944b-e07fc1f90ae7',
      userId: 'b6d9a2e0-1c4f-4d8a-9b2c-111111111111',
      title: 'Verify Clean Architecture boundaries',
      description: 'Ensure Domain and Application remain pure.',
      status: 'InProgress',
      dueDate: '2026-12-05',
      createdAtUtc: '2026-11-30T19:00:00Z',
      updatedAtUtc: '2026-11-30T19:00:00Z',
    };

    const fixture = TestBed.createComponent(TaskCardComponent);
    fixture.componentRef.setInput('task', sampleTask);
    fixture.detectChanges();

    let deletedTask: TaskItemDto | null = null;
    fixture.componentInstance.deleteConfirmed.subscribe((t) => {
      deletedTask = t;
    });

    const el = fixture.nativeElement as HTMLElement;
    const deleteBtn = el.querySelector('[data-testid="task-delete-btn"]') as HTMLButtonElement;
    expect(deleteBtn).toBeTruthy();

    deleteBtn.click();
    fixture.detectChanges();

    const confirmBtn = el.querySelector(
      '[data-testid="task-confirm-delete-btn"]',
    ) as HTMLButtonElement;
    const cancelBtn = el.querySelector(
      '[data-testid="task-cancel-delete-btn"]',
    ) as HTMLButtonElement;
    expect(confirmBtn).toBeTruthy();
    expect(cancelBtn).toBeTruthy();

    confirmBtn.click();
    fixture.detectChanges();

    expect(deletedTask).toEqual(sampleTask);
  });
});
