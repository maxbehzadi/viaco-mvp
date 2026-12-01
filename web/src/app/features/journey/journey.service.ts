import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';

export type JourneyStepState = 'Completed' | 'Active' | 'Locked';

export interface JourneyStepView {
  stepId: string;
  orderIndex: number;
  stepKey: string;
  title: string;
  subtitle: string;
  timelineBadge: string;
  state: JourneyStepState;
  contentMarkdown: string | null;
}

export interface MyJourneyView {
  assignmentId: string;
  tenantId: string;
  pinnedTemplateVersionNo: number;
  roleKey: string;
  mentorName: string;
  completedCount: number;
  totalSteps: number;
  steps: JourneyStepView[];
}

export interface CompleteStepResult {
  assignmentId: string;
  completedStepKey: string;
  completedCount: number;
  totalSteps: number;
  unlockedNextStepKey: string | null;
}

export interface TechnicalIntroDetails {
  product: string;
  component: string;
  feature: string;
  dependencies: string[];
  historicalBugs: {
    revisionId: string;
    title: string;
    problem: string;
    rootCause?: string | null;
    solution: string;
    sourceUri: string;
  }[];
  codeReferences: {
    filePath: string;
    commitSha: string;
    startLine: number;
    endLine: number;
    requiredAclGroup: string;
    codeSnippet: string;
  }[];
  safeFirstTask: {
    title: string;
    description: string;
    targetFile: string;
    verificationCommand: string;
  };
}

@Injectable({ providedIn: 'root' })
export class JourneyService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(DemoSessionStateService);

  readonly currentStepScope = signal<string>('step-1-company');

  private authHeaders(): HttpHeaders {
    return new HttpHeaders({
      Authorization: `Bearer ${this.session.authToken()}`,
    });
  }

  getCurrentJourney(): Observable<MyJourneyView> {
    return this.http.get<MyJourneyView>('/api/v1/journey/current', {
      headers: this.authHeaders(),
    });
  }

  completeStep(stepKey: string): Observable<CompleteStepResult> {
    return this.http.post<CompleteStepResult>(
      `/api/v1/journey/steps/${stepKey}/complete`,
      {},
      { headers: this.authHeaders() },
    );
  }

  getStep6Details(): Observable<TechnicalIntroDetails> {
    return this.http.get<TechnicalIntroDetails>('/api/v1/journey/steps/step-6-technical/details', {
      headers: this.authHeaders(),
    });
  }
}
