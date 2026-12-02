import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';

export interface ManagementMetrics {
  aktiv: number;
  dieseWoche: number;
  abschlussquote: number;
  totalOnboardings: number;
  computedAtUtc: string;
}

export interface ChecklistStepStatus {
  orderIndex: number;
  stepKey: string;
  title: string;
  completed: boolean;
}

export interface QualitativeIndicator {
  label: string;
  percent: number;
}

export interface OnboardingEmployeeDetail {
  assignmentId: string;
  employeeUserId: string;
  employeeName: string;
  roleKey: string;
  teamKey: string;
  mentorName: string;
  standort: string;
  journeyStart: string;
  completedCount: number;
  totalSteps: number;
  status: string;
  checklist: ChecklistStepStatus[];
  qualitativeIndicators: QualitativeIndicator[];
  activeAccessGrants: string[];
}

@Injectable({ providedIn: 'root' })
export class ManagementHubService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(DemoSessionStateService);

  private authHeaders(): HttpHeaders {
    return new HttpHeaders({
      Authorization: `Bearer ${this.session.authToken()}`,
    });
  }

  getMetrics(): Observable<ManagementMetrics> {
    return this.http.get<ManagementMetrics>('/api/v1/management/metrics', {
      headers: this.authHeaders(),
    });
  }

  getOnboardings(): Observable<OnboardingEmployeeDetail[]> {
    return this.http.get<OnboardingEmployeeDetail[]>('/api/v1/management/onboardings', {
      headers: this.authHeaders(),
    });
  }
}
