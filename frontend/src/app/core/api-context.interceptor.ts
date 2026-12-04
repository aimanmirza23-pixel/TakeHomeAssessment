import { inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';
import { APP_ENVIRONMENT } from './app-environment';
import { RoleContextService } from './role-context.service';

export const apiContextInterceptor: HttpInterceptorFn = (request, next) => {
  const environment = inject(APP_ENVIRONMENT);
  const apiBaseUrl = environment.apiBaseUrl.replace(/\/$/, '');
  if (request.url !== apiBaseUrl && !request.url.startsWith(`${apiBaseUrl}/`)) {
    return next(request);
  }

  const roleContext = inject(RoleContextService).context();
  let headers = request.headers;

  if (
    request.method === 'POST'
    && (request.url === `${apiBaseUrl}/claims` || request.url.startsWith(`${apiBaseUrl}/claims/`))
    && !headers.has('Idempotency-Key')
  ) {
    headers = headers.set('Idempotency-Key', crypto.randomUUID());
  }

  if (!headers.has('X-Correlation-Id')) {
    headers = headers.set('X-Correlation-Id', crypto.randomUUID());
  }

  if (environment.developmentRoleHeaders) {
    headers = headers
      .set('X-User-Role', roleContext.role)
      .set('X-Market-Codes', roleContext.marketCodes.join(','));

    if (roleContext.userId.trim()) {
      headers = headers.set('X-User-Id', roleContext.userId.trim());
    } else {
      headers = headers.delete('X-User-Id');
    }
  } else {
    headers = headers
      .delete('X-User-Role')
      .delete('X-User-Id')
      .delete('X-Market-Codes');
  }

  return next(request.clone({ headers }));
};
