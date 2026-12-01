import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApiHealthService } from './api-health.service';

describe('ApiHealthService', () => {
  let service: ApiHealthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), ApiHealthService],
    });
    service = TestBed.inject(ApiHealthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should request /health/live and return parsed health status', () => {
    let actualStatus: string | undefined;

    service.checkLiveness().subscribe((result) => {
      actualStatus = result.status;
    });

    const req = httpMock.expectOne('/health/live');
    expect(req.request.method).toBe('GET');
    req.flush({ status: 'Healthy', totalDurationMs: 1.2, checks: [] });

    expect(actualStatus).toBe('Healthy');
  });
});
