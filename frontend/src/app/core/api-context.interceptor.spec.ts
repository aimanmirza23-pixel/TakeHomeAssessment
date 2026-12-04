import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AppEnvironment, APP_ENVIRONMENT } from './app-environment';
import { apiContextInterceptor } from './api-context.interceptor';
import { RoleContextService } from './role-context.service';

describe('apiContextInterceptor', () => {
  describe('in development', () => {
    beforeEach(() => configureTestBed({
      production: false,
      apiBaseUrl: '/api',
      developmentRoleHeaders: true,
    }));

    it('adds correlation and selected role context to API requests only', () => {
      const context = TestBed.inject(RoleContextService);
      context.setRole('ClaimsOfficer');
      context.setUserId('officer-demo-1');
      context.toggleMarket('SG');

      TestBed.inject(HttpClient).get('/api/worklist').subscribe();
      const request = TestBed.inject(HttpTestingController).expectOne('/api/worklist');

      expect(request.request.headers.get('X-Correlation-Id')).toMatch(
        /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i,
      );
      expect(request.request.headers.get('X-User-Role')).toBe('ClaimsOfficer');
      expect(request.request.headers.get('X-User-Id')).toBe('officer-demo-1');
      expect(request.request.headers.get('X-Market-Codes')).toBe('TH,SG');
      request.flush({});

      TestBed.inject(HttpClient).get('https://example.test/data').subscribe();
      const externalRequest = TestBed.inject(HttpTestingController).expectOne(
        'https://example.test/data',
      );
      expect(externalRequest.request.headers.has('X-Correlation-Id')).toBe(false);
      expect(externalRequest.request.headers.has('X-User-Role')).toBe(false);
      externalRequest.flush({});
    });

    it('adds idempotency keys to claim mutations and preserves supplied keys', () => {
      const client = TestBed.inject(HttpClient);
      client.post('/api/claims', {}).subscribe();
      const createRequest = TestBed.inject(HttpTestingController).expectOne('/api/claims');
      expect(createRequest.request.headers.get('Idempotency-Key')).toMatch(
        /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i,
      );
      createRequest.flush({});

      client
        .post('/api/claims/claim-123/assign', {}, { headers: { 'Idempotency-Key': 'retry-key' } })
        .subscribe();
      const mutationRequest = TestBed.inject(HttpTestingController).expectOne(
        '/api/claims/claim-123/assign',
      );
      expect(mutationRequest.request.headers.get('Idempotency-Key')).toBe('retry-key');
      mutationRequest.flush({});
    });

    it('does not add idempotency keys to claim reads or unrelated POSTs', () => {
      const client = TestBed.inject(HttpClient);
      client.get('/api/claims').subscribe();
      const readRequest = TestBed.inject(HttpTestingController).expectOne('/api/claims');
      expect(readRequest.request.headers.has('Idempotency-Key')).toBe(false);
      readRequest.flush({});

      client.post('/api/workload/summary', {}).subscribe();
      const unrelatedRequest = TestBed.inject(HttpTestingController).expectOne(
        '/api/workload/summary',
      );
      expect(unrelatedRequest.request.headers.has('Idempotency-Key')).toBe(false);
      unrelatedRequest.flush({});
    });
  });

  describe('in production', () => {
    beforeEach(() => configureTestBed({
      production: true,
      apiBaseUrl: '/api',
      developmentRoleHeaders: false,
    }));

    it('keeps correlation IDs but strips development role headers', () => {
      TestBed.inject(HttpClient)
        .get('/api/claims', {
          headers: {
            'X-User-Role': 'Manager',
            'X-User-Id': 'demo',
            'X-Market-Codes': 'TH',
          },
        })
        .subscribe();

      const request = TestBed.inject(HttpTestingController).expectOne('/api/claims');
      expect(request.request.headers.has('X-Correlation-Id')).toBe(true);
      expect(request.request.headers.has('X-User-Role')).toBe(false);
      expect(request.request.headers.has('X-User-Id')).toBe(false);
      expect(request.request.headers.has('X-Market-Codes')).toBe(false);
      request.flush({});
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());
});

function configureTestBed(environment: AppEnvironment): void {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([apiContextInterceptor])),
      provideHttpClientTesting(),
      { provide: APP_ENVIRONMENT, useValue: environment },
    ],
  });
}
