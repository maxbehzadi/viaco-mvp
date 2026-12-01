import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface HealthCheckEntry {
  name: string;
  status: string;
  description?: string;
  durationMs: number;
}

export interface HealthReport {
  status: string;
  totalDurationMs: number;
  checks: HealthCheckEntry[];
}

@Injectable({ providedIn: 'root' })
export class ApiHealthService {
  private readonly http = inject(HttpClient);

  checkLiveness(): Observable<HealthReport> {
    return this.http.get<HealthReport>('/health/live');
  }

  checkReadiness(): Observable<HealthReport> {
    return this.http.get<HealthReport>('/health/ready');
  }
}
