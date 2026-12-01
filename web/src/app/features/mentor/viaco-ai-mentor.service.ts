import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';

export interface MentorCitation {
  revisionId: string;
  sourceUri: string;
  lineRange: string;
  title: string;
  isSupersededWarning: boolean;
}

export interface KnowledgeGapSuggestion {
  stepKey: string;
  topic: string;
}

export interface AskMentorResponse {
  status: 'ANSWERED' | 'INSUFFICIENT_EVIDENCE';
  answer: string;
  citations: MentorCitation[];
  suggestedKnowledgeGap: KnowledgeGapSuggestion | null;
}

@Injectable({ providedIn: 'root' })
export class ViacoAiMentorService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(DemoSessionStateService);

  ask(stepKey: string, question: string): Observable<AskMentorResponse> {
    const headers = new HttpHeaders({
      Authorization: `Bearer ${this.session.authToken()}`,
    });

    return this.http.post<AskMentorResponse>(
      '/api/v1/journey/mentor/ask',
      { stepKey, question },
      { headers },
    );
  }
}
