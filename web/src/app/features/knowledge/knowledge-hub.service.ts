import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';

export interface CreateCaptureResponse {
  captureId: string;
  proposalId: string;
  state: string;
  createdNew: boolean;
}

export interface EvidenceSpanDto {
  evidenceId: string;
  sourceUri: string;
  startOffset: number;
  endOffset: number;
  excerpt: string;
}

export interface ExtractedCandidateResponse {
  captureId: string;
  proposalId: string;
  state: string;
  problem: string;
  context: string;
  rootCause?: string | null;
  solution: string;
  productKey: string;
  featureKey: string;
  evidenceSpans: EvidenceSpanDto[];
  confidenceScore: number;
  riskLevel: string;
}

export interface ApproveProposalResponse {
  proposalId: string;
  revisionId?: string | null;
  knowledgeUnitId?: string | null;
  revisionNo: number;
  status: string;
}

@Injectable({ providedIn: 'root' })
export class KnowledgeHubService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(DemoSessionStateService);

  private authHeaders(): HttpHeaders {
    return new HttpHeaders({
      Authorization: `Bearer ${this.session.authToken()}`,
    });
  }

  createCapture(channel: 'Text' | 'Voice', rawText: string, productKey: string): Observable<CreateCaptureResponse> {
    const idempotencyKey = `ui-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;
    return this.http.post<CreateCaptureResponse>(
      '/api/v1/captures',
      {
        channel,
        rawText,
        idempotencyKey,
        productKey,
        featureKey: 'general',
      },
      { headers: this.authHeaders() },
    );
  }

  confirmTranscript(captureId: string, editedTranscript: string): Observable<{ state: string }> {
    return this.http.post<{ state: string }>(
      `/api/v1/captures/${captureId}/transcript`,
      { editedTranscript },
      { headers: this.authHeaders() },
    );
  }

  extractCandidate(captureId: string): Observable<ExtractedCandidateResponse> {
    return this.http.post<ExtractedCandidateResponse>(
      `/api/v1/captures/${captureId}/extract`,
      {},
      { headers: this.authHeaders() },
    );
  }

  approveProposal(
    proposalId: string,
    overrideProblem: string,
    overrideSolution: string,
  ): Observable<ApproveProposalResponse> {
    return this.http.post<ApproveProposalResponse>(
      `/api/v1/knowledge/proposals/${proposalId}/approve`,
      {
        stepKeys: ['step-6-technical'],
        overrideProblem,
        overrideSolution,
      },
      { headers: this.authHeaders() },
    );
  }
}
