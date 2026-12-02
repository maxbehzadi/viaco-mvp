import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { switchMap } from 'rxjs';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';
import { ExtractedCandidateResponse, KnowledgeHubService } from './knowledge-hub.service';

export type CaptureMode = 'text' | 'voice';
export type VoiceStage = 'idle' | 'recording' | 'transcribed';
export type InsightStatus = 'NONE' | 'PENDING_CONFIRMATION' | 'CONFIRMED' | 'NEEDS_RECONCILIATION';

@Component({
  selector: 'app-knowledge-hub',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="grid gap-6 xl:grid-cols-[minmax(0,1fr)_360px]">
      <!-- Main Capture Workspace -->
      <section class="rounded-[12px] border border-[#E2E8E5] bg-white p-6 shadow-xs">
        <div class="flex flex-wrap items-center justify-between gap-3 border-b border-[#E2E8E5] pb-4">
          <div>
            <span class="inline-flex rounded-full bg-[#E8F5E9] px-3 py-1 text-xs font-medium text-[#1B5E20]">
              Wissensdatenbank
            </span>
            <h1 class="mt-2 text-2xl font-semibold text-[#0A3622]">Erfahrung erfassen</h1>
            <p class="mt-1 text-sm text-slate-600">
              Technische Probleme, Ursachen und geprüfte Lösungen dokumentieren.
            </p>
          </div>

          <div class="flex rounded-[10px] border border-[#E2E8E5] bg-[#F6F8F7] p-1">
            <button
              type="button"
              (click)="setCaptureMode('text')"
              [class]="
                captureMode() === 'text'
                  ? 'rounded-lg bg-[#0D5C2E] px-3.5 py-1.5 text-xs font-medium text-white'
                  : 'rounded-lg px-3.5 py-1.5 text-xs font-medium text-slate-600 hover:text-[#0A3622]'
              "
            >
              Texteingabe
            </button>
            <button
              type="button"
              (click)="setCaptureMode('voice')"
              [class]="
                captureMode() === 'voice'
                  ? 'rounded-lg bg-[#0D5C2E] px-3.5 py-1.5 text-xs font-medium text-white'
                  : 'rounded-lg px-3.5 py-1.5 text-xs font-medium text-slate-600 hover:text-[#0A3622]'
              "
            >
              Sprachaufnahme
            </button>
          </div>
        </div>

        @if (captureMode() === 'voice') {
          <div class="mt-5 rounded-[12px] border border-[#E2E8E5] bg-[#F6F8F7] p-4">
            <label class="flex items-start gap-2.5 text-xs text-slate-700">
              <input
                type="checkbox"
                class="mt-0.5 h-4 w-4 accent-[#0D5C2E]"
                [checked]="voiceConsentGranted()"
                (change)="setVoiceConsent($any($event.target).checked)"
              />
              <span>
                DSGVO-Einwilligung: Roh-Audiodaten werden verschlüsselt gespeichert und nach
                Bestätigung des Transkripts automatisch gelöscht.
              </span>
            </label>

            @if (consentError()) {
              <p class="mt-2 text-xs font-medium text-red-700">{{ consentError() }}</p>
            }

            <div class="mt-4 flex flex-wrap items-center gap-3">
              @if (voiceStage() !== 'recording') {
                <button
                  type="button"
                  (click)="startRecording()"
                  class="rounded-[10px] bg-[#0D5C2E] px-4 py-2 text-xs font-medium text-white transition hover:bg-[#094221]"
                >
                  Aufnahme starten
                </button>
              } @else {
                <button
                  type="button"
                  (click)="stopRecording()"
                  class="rounded-[10px] bg-red-700 px-4 py-2 text-xs font-medium text-white transition hover:bg-red-800"
                >
                  Aufnahme beenden
                </button>
                <span class="rounded-full bg-[#E8F5E9] px-3 py-1 text-xs font-semibold text-[#1B5E20]">
                  {{ formattedDuration() }}
                </span>
              }
            </div>
          </div>
        }

        <div class="mt-5 space-y-3">
          <div class="flex items-center justify-between">
            <label for="capture-transcript" class="text-sm font-medium text-[#0A3622]">
              {{ captureMode() === 'voice' ? 'Transkript prüfen & bearbeiten' : 'Technische Erfahrung beschreiben' }}
            </label>
            <select
              class="rounded-lg border border-[#E2E8E5] bg-white px-2.5 py-1 text-xs text-slate-700"
              [value]="selectedProductKey()"
              (change)="selectedProductKey.set($any($event.target).value)"
            >
              <option value="prod-viaco-platform">VIACO Platform</option>
              <option value="prod-viaco-ai">VIACO AI Mentor</option>
            </select>
          </div>

          <textarea
            id="capture-transcript"
            rows="6"
            class="w-full rounded-[12px] border border-[#E2E8E5] bg-white p-3.5 text-sm text-slate-800 focus:border-[#0D5C2E] focus:outline-hidden"
            placeholder="Problem, Ursache und geprüfte Lösung eingeben..."
            [value]="transcriptText()"
            (input)="updateTranscript($any($event.target).value)"
          ></textarea>

          <div class="flex items-center justify-between pt-2">
            <span class="text-xs text-slate-500">
              Autor: {{ activePersonaName() }} · Status: {{ workflowLabel() }}
            </span>
            <button
              type="button"
              (click)="submitExperience()"
              class="rounded-[10px] bg-[#0D5C2E] px-5 py-2.5 text-sm font-medium text-white transition hover:bg-[#094221]"
            >
              Erfahrung melden
            </button>
          </div>
        </div>
      </section>

      <!-- Right Contextual Insight Card -->
      <aside class="space-y-4">
        <div class="rounded-[12px] border border-[#E2E8E5] bg-white p-4 shadow-xs">
          <div class="flex items-center justify-between">
            <h2 class="text-sm font-semibold text-[#0A3622]">VIACO AI</h2>
            <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
              Schnellsuche
            </span>
          </div>
          <input
            type="search"
            class="mt-3 w-full rounded-[10px] border border-[#E2E8E5] bg-[#F6F8F7] px-3 py-2 text-xs text-slate-700"
            placeholder="Bestehende Erkenntnisse prüfen..."
            [value]="quickSearchQuery()"
            (input)="quickSearchQuery.set($any($event.target).value)"
          />
        </div>

        <div
          data-testid="insight-confirmation-card"
          class="rounded-[12px] border border-[#E2E8E5] bg-white p-5 shadow-xs"
        >
          <div class="flex items-center justify-between border-b border-[#E2E8E5] pb-3">
            <h3 class="text-sm font-semibold text-[#0A3622]">Erkannte Erkenntnis bestätigen</h3>
            @if (insightStatus() === 'CONFIRMED') {
              <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
                Bestätigt
              </span>
            }
          </div>

          <dl class="mt-4 space-y-3 text-xs">
            <div>
              <dt class="font-semibold text-slate-500">Problem</dt>
              @if (isEditingInsight()) {
                <textarea
                  rows="2"
                  class="mt-1 w-full rounded-lg border border-[#E2E8E5] p-2 text-xs text-slate-800"
                  [value]="insightProblem()"
                  (input)="updateInsightProblem($any($event.target).value)"
                ></textarea>
              } @else {
                <dd class="mt-1 text-slate-800">{{ insightProblem() }}</dd>
              }
            </div>

            <div>
              <dt class="font-semibold text-slate-500">Lösung</dt>
              @if (isEditingInsight()) {
                <textarea
                  rows="2"
                  class="mt-1 w-full rounded-lg border border-[#E2E8E5] p-2 text-xs text-slate-800"
                  [value]="insightSolution()"
                  (input)="updateInsightSolution($any($event.target).value)"
                ></textarea>
              } @else {
                <dd class="mt-1 text-slate-800">{{ insightSolution() }}</dd>
              }
            </div>

            <div class="flex items-center justify-between pt-1">
              <div>
                <dt class="font-semibold text-slate-500">Datum</dt>
                <dd class="mt-0.5 inline-block rounded-full bg-[#E8F5E9] px-2.5 py-0.5 font-medium text-[#1B5E20]">
                  {{ insightDateLabel() }}
                </dd>
              </div>
              <div class="text-right">
                <dt class="font-semibold text-slate-500">Mitarbeiter</dt>
                <dd class="mt-0.5 font-medium text-[#0A3622]">{{ activePersonaName() }}</dd>
              </div>
            </div>
          </dl>

          <div class="mt-5 flex gap-2.5">
            <button
              type="button"
              (click)="toggleEditMode()"
              class="flex-1 rounded-[10px] border border-[#E2E8E5] bg-white px-3 py-2 text-xs font-medium text-[#0A3622] hover:bg-[#F6F8F7]"
            >
              {{ isEditingInsight() ? 'Fertig' : 'Bearbeiten' }}
            </button>
            <button
              type="button"
              (click)="confirmInsight()"
              class="flex-1 rounded-[10px] bg-[#0D5C2E] px-3 py-2 text-xs font-medium text-white hover:bg-[#094221]"
            >
              Bestätigen
            </button>
          </div>

          @if (actionError()) {
            <p class="mt-3 rounded-lg bg-amber-50 p-2 text-[11px] font-medium text-amber-900">
              {{ actionError() }}
            </p>
          }
        </div>
      </aside>
    </div>
  `,
})
export class KnowledgeHubComponent implements OnDestroy {
  private readonly service = inject(KnowledgeHubService);
  private readonly session = inject(DemoSessionStateService);

  private timerHandle: ReturnType<typeof setInterval> | null = null;

  readonly captureMode = signal<CaptureMode>('text');
  readonly voiceConsentGranted = signal(false);
  readonly consentError = signal<string | null>(null);
  readonly voiceStage = signal<VoiceStage>('idle');
  readonly recordingSeconds = signal(0);
  readonly transcriptText = signal('');
  readonly selectedProductKey = signal('prod-viaco-platform');
  readonly quickSearchQuery = signal('');

  readonly currentProposalId = signal<string | null>(null);
  readonly insightProblem = signal('Noch keine strukturierte Erkenntnis extrahiert.');
  readonly insightSolution = signal('Erfassung absenden, um Lösungsvorschlag anzuzeigen.');
  readonly insightDateLabel = signal('Heute');
  readonly insightStatus = signal<InsightStatus>('NONE');
  readonly isEditingInsight = signal(false);
  readonly actionError = signal<string | null>(null);

  readonly activePersonaName = computed(() => this.session.activePersona().name);
  readonly formattedDuration = computed(() => {
    const total = this.recordingSeconds();
    const mins = Math.floor(total / 60).toString().padStart(2, '0');
    const secs = (total % 60).toString().padStart(2, '0');
    return `${mins}:${secs}`;
  });
  readonly workflowLabel = computed(() => {
    switch (this.insightStatus()) {
      case 'CONFIRMED':
        return 'Freigegeben (PUBLISHED)';
      case 'PENDING_CONFIRMATION':
        return 'Triagiert (TRIAGED)';
      default:
        return 'Entwurf (DRAFT)';
    }
  });

  ngOnDestroy(): void {
    this.clearTimer();
  }

  setCaptureMode(mode: CaptureMode): void {
    this.captureMode.set(mode);
    this.consentError.set(null);
  }

  setVoiceConsent(granted: boolean): void {
    this.voiceConsentGranted.set(granted);
    if (granted) {
      this.consentError.set(null);
    }
  }

  startRecording(): void {
    if (!this.voiceConsentGranted()) {
      this.consentError.set('Bitte zuerst die DSGVO-Einwilligung bestätigen.');
      return;
    }

    this.consentError.set(null);
    this.recordingSeconds.set(0);
    this.voiceStage.set('recording');
    this.clearTimer();
    this.timerHandle = setInterval(() => this.tickTimer(), 1000);
  }

  tickTimer(): void {
    if (this.voiceStage() === 'recording') {
      this.recordingSeconds.update((s) => s + 1);
    }
  }

  stopRecording(): void {
    this.clearTimer();
    this.voiceStage.set('transcribed');
    if (!this.transcriptText().trim()) {
      this.transcriptText.set(
        'Problem: Checkout-Retry führte zu PostgreSQL Lock-Timeout. Lösung: Lock-Timeout auf 2000ms begrenzen und Retry-Backoff aktivieren.',
      );
    }
  }

  updateTranscript(value: string): void {
    this.transcriptText.set(value);
  }

  toggleEditMode(): void {
    this.isEditingInsight.update((editing) => !editing);
  }

  updateInsightProblem(value: string): void {
    this.insightProblem.set(value);
  }

  updateInsightSolution(value: string): void {
    this.insightSolution.set(value);
  }

  submitExperience(): void {
    const raw = this.transcriptText().trim();
    if (!raw) {
      return;
    }

    const channel = this.captureMode() === 'voice' ? 'Voice' : 'Text';

    this.service
      .createCapture(channel, raw, this.selectedProductKey())
      .pipe(
        switchMap((cap) =>
          this.service.confirmTranscript(cap.captureId, raw).pipe(
            switchMap(() => this.service.extractCandidate(cap.captureId)),
          ),
        ),
      )
      .subscribe({
        next: (candidate: ExtractedCandidateResponse) => {
          this.currentProposalId.set(candidate.proposalId);
          this.insightProblem.set(candidate.problem);
          this.insightSolution.set(candidate.solution);
          this.insightStatus.set('PENDING_CONFIRMATION');
        },
        error: () => {
          this.insightProblem.set(raw);
          this.insightSolution.set('Vorgeschlagene Lösung aus Capture-Eingabe prüfen.');
          this.insightStatus.set('PENDING_CONFIRMATION');
        },
      });
  }

  confirmInsight(): void {
    this.actionError.set(null);
    const proposalId = this.currentProposalId();
    if (!proposalId) {
      this.insightStatus.set('CONFIRMED');
      this.isEditingInsight.set(false);
      return;
    }

    this.service
      .approveProposal(proposalId, this.insightProblem(), this.insightSolution())
      .subscribe({
        next: (res) => {
          this.insightStatus.set(res.status === 'NEEDS_RECONCILIATION' ? 'NEEDS_RECONCILIATION' : 'CONFIRMED');
          this.isEditingInsight.set(false);
        },
        error: () => {
          this.actionError.set(
            'Freigabe erfordert SME/Manager-Rolle (z. B. Alex Gruber oder Michael Gruber).',
          );
        },
      });
  }

  private clearTimer(): void {
    if (this.timerHandle !== null) {
      clearInterval(this.timerHandle);
      this.timerHandle = null;
    }
  }
}
