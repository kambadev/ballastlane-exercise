# Skill: Modern Angular Architecture

## Standards
1. **Standalone & Signals First:** Use Angular standalone components, `input()` / `output()` functions, and `signal()` / `computed()` for local state. Avoid legacy `NgModules` unless required.
2. **Performance & Clean Code:**
   - Set `ChangeDetectionStrategy.OnPush` on all components.
   - Use modern control flow syntax (`@if`, `@for` with `track`, `@switch`).
   - Keep components thin (presentation only); move all HTTP calls and state transformations into injectable services (`inject(HttpClient)`).
3. **Environment Configuration:**
   - Read API base URL from `src/environments/environment.ts` (swapped cleanly during `ng build --configuration=production` or injected via Nginx config in Docker).
4. **Testability:**
   - Add `data-testid` attributes to all interactive form controls, submit buttons, and list containers for deterministic Playwright QA verification.
