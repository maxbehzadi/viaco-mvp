import { Component, inject, signal } from '@angular/core';
import { JourneyService } from '../journey/journey.service';
import { KnowledgeGapSuggestion, MentorCitation, ViacoAiMentorService } from './viaco-ai-mentor.service';

export interface MentorChatMessage {
  id: string;
  sender: 'user' | 'ai';
  text: string;
  citations: MentorCitation[];
  isInsufficientEvidence: boolean;
  knowledgeGap: KnowledgeGapSuggestion | null;
}

@Component({
  selector: 'app-viaco-ai-mentor',
  standalone: true,
  template: `
    <div class="flex h-full flex-col justify-between">
      <div>
        <div class="border-b border-[#E2E8E5] pb-3">
          <div class="flex items-center justify-between">
            <h2 class="text-sm font-semibold text-[#0A3622]">VIACO AI</h2>
            <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
              {{ journeyService.currentStepScope() }}
            </span>
          </div>
          <p class="mt-0.5 text-xs text-slate-500">Dein persönlicher Onboarding-Mentor</p>
        </div>

        <!-- Chat Message Stream -->
        <div class="mt-4 max-h-[420px] space-y-3 overflow-y-auto pr-1">
          @if (messages().length === 0) {
            <div class="rounded-[12px] border border-[#E2E8E5] bg-[#F6F8F7] p-3 text-xs text-slate-600">
              Stelle Fragen zum aktuellen Onboarding-Schritt. Antworten stützen sich ausschließlich auf
              freigegebene Quellen.
            </div>
          }

          @for (msg of messages(); track msg.id) {
            <div
              [class]="
                msg.sender === 'user'
                  ? 'ml-6 rounded-[12px] bg-[#E8F5E9] p-3 text-xs text-[#1B5E20]'
                  : 'mr-2 rounded-[12px] border border-[#E2E8E5] bg-white p-3 text-xs text-slate-800'
              "
            >
              @if (msg.isInsufficientEvidence) {
                <div class="rounded-lg border border-amber-300 bg-amber-50 p-2 text-amber-900">
                  <div class="font-semibold">Unzureichende Evidenz — Wissenslücke melden</div>
                  @if (msg.knowledgeGap; as gap) {
                    <div class="mt-1 text-[11px]">
                      Thema für Schritt <code>{{ gap.stepKey }}</code>: {{ gap.topic }}
                    </div>
                  }
                </div>
              } @else {
                <p class="whitespace-pre-line leading-relaxed">{{ msg.text }}</p>
              }

              @if (msg.citations.length > 0) {
                <div class="mt-2.5 flex flex-wrap gap-1.5">
                  @for (citation of msg.citations; track citation.revisionId) {
                    <button
                      type="button"
                      (click)="selectCitation(citation)"
                      class="inline-flex items-center gap-1 rounded-full border border-[#2E8B3E]/30 bg-[#E8F5E9] px-2.5 py-1 text-[11px] font-medium text-[#1B5E20] hover:bg-[#d8eedb]"
                    >
                      <span>Quelle: {{ citation.title }}</span>
                      @if (citation.isSupersededWarning) {
                        <span class="rounded bg-amber-200 px-1 text-[10px] font-semibold text-amber-900">
                          !
                        </span>
                      }
                    </button>
                  }
                </div>
              }
            </div>
          }
        </div>

        <!-- Clickable Citation Detail Drawer -->
        @if (selectedCitation(); as cited) {
          <div
            data-testid="citation-drawer"
            class="mt-4 rounded-[12px] border border-[#E2E8E5] bg-[#F6F8F7] p-3 text-xs"
          >
            <div class="flex items-center justify-between">
              <strong class="text-[#0A3622]">Quelle: {{ cited.title }}</strong>
              <button
                type="button"
                (click)="selectedCitation.set(null)"
                class="text-[11px] text-slate-500 hover:text-slate-800"
              >
                Schließen
              </button>
            </div>
            <div class="mt-1 font-mono text-[11px] text-slate-600">
              [{{ cited.revisionId }}:{{ cited.sourceUri }}:{{ cited.lineRange }}]
            </div>
            @if (cited.isSupersededWarning) {
              <div class="mt-2 rounded bg-amber-100 px-2 py-1 text-[11px] font-medium text-amber-900">
                Veralteter Stand: Diese Revision wurde durch eine neuere Version ersetzt.
              </div>
            }
          </div>
        }
      </div>

      <!-- Bottom Input -->
      <form
        class="mt-4 flex gap-2 border-t border-[#E2E8E5] pt-3"
        (submit)="$event.preventDefault(); sendQuestion()"
      >
        <input
          type="text"
          class="min-w-0 flex-1 rounded-[10px] border border-[#E2E8E5] bg-[#F6F8F7] px-3 py-2 text-xs text-slate-800 focus:border-[#0D5C2E] focus:outline-hidden"
          placeholder="Stelle eine Frage ..."
          [value]="questionInput()"
          (input)="questionInput.set($any($event.target).value)"
        />
        <button
          type="submit"
          class="rounded-[10px] bg-[#0D5C2E] px-3.5 py-2 text-xs font-medium text-white hover:bg-[#094221]"
        >
          Senden
        </button>
      </form>
    </div>
  `,
})
export class ViacoAiMentorComponent {
  private readonly mentorService = inject(ViacoAiMentorService);
  protected readonly journeyService = inject(JourneyService);

  readonly questionInput = signal('');
  readonly messages = signal<MentorChatMessage[]>([]);
  readonly selectedCitation = signal<MentorCitation | null>(null);

  sendQuestion(): void {
    const query = this.questionInput().trim();
    if (!query) {
      return;
    }

    const userMsg: MentorChatMessage = {
      id: `u-${Date.now()}-${Math.random()}`,
      sender: 'user',
      text: query,
      citations: [],
      isInsufficientEvidence: false,
      knowledgeGap: null,
    };

    this.messages.update((list) => [...list, userMsg]);
    this.questionInput.set('');

    const stepKey = this.journeyService.currentStepScope();
    this.mentorService.ask(stepKey, query).subscribe({
      next: (res) => {
        const aiMsg: MentorChatMessage = {
          id: `a-${Date.now()}-${Math.random()}`,
          sender: 'ai',
          text: res.answer,
          citations: res.citations,
          isInsufficientEvidence: res.status === 'INSUFFICIENT_EVIDENCE',
          knowledgeGap: res.suggestedKnowledgeGap,
        };
        this.messages.update((list) => [...list, aiMsg]);
      },
      error: () => {
        const errMsg: MentorChatMessage = {
          id: `a-err-${Date.now()}`,
          sender: 'ai',
          text: 'Dieser Schritt ist noch gesperrt oder die Anfrage konnte nicht verifiziert werden.',
          citations: [],
          isInsufficientEvidence: false,
          knowledgeGap: null,
        };
        this.messages.update((list) => [...list, errMsg]);
      },
    });
  }

  selectCitation(citation: MentorCitation): void {
    this.selectedCitation.set(citation);
  }
}
