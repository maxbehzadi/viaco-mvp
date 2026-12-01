import { Component, OnInit, computed, inject, signal } from '@angular/core';
import {
  JourneyService,
  JourneyStepView,
  MyJourneyView,
  TechnicalIntroDetails,
} from './journey.service';

@Component({
  selector: 'app-onboarding-journey',
  standalone: true,
  template: `
    <div class="grid gap-6 lg:grid-cols-[260px_minmax(0,1fr)]">
      <!-- Left 7-Step Stepper -->
      <nav
        aria-label="Onboarding Schritte"
        class="rounded-[12px] border border-[#E2E8E5] bg-white p-4 shadow-xs"
      >
        <div class="mb-3 flex items-center justify-between border-b border-[#E2E8E5] pb-3">
          <h2 class="text-xs font-semibold uppercase tracking-wider text-[#0A3622]">
            Onboarding-Pfad
          </h2>
          <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
            {{ completedCount() }} / {{ totalSteps() }}
          </span>
        </div>

        <ol class="space-y-2">
          @for (step of steps(); track step.stepKey) {
            <li>
              <button
                type="button"
                [disabled]="step.state === 'Locked'"
                (click)="selectStep(step.stepKey)"
                [class]="stepButtonClasses(step)"
              >
                <span
                  [class]="stepIndexBadgeClasses(step)"
                  aria-hidden="true"
                >
                  {{ step.state === 'Completed' ? '✓' : step.orderIndex }}
                </span>
                <div class="min-w-0 flex-1 text-left">
                  <div class="truncate text-xs font-semibold">{{ step.title }}</div>
                  <div class="truncate text-[11px] opacity-75">
                    {{ step.state === 'Locked' ? 'Gesperrt' : step.timelineBadge }}
                  </div>
                </div>
              </button>
            </li>
          }
        </ol>
      </nav>

      <!-- Active Lesson Content Card -->
      <section class="rounded-[12px] border border-[#E2E8E5] bg-white p-6 shadow-xs">
        @if (activeStep(); as step) {
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8E5] pb-4">
            <div>
              <span
                class="inline-flex rounded-full bg-[#E8F5E9] px-3 py-1 text-xs font-medium text-[#1B5E20]"
              >
                {{ step.timelineBadge }}
              </span>
              <h1 class="mt-2 text-2xl font-semibold text-[#0A3622]">
                Schritt {{ step.orderIndex }}: {{ step.title }}
              </h1>
              <p class="mt-1 text-sm text-slate-600">{{ step.subtitle }}</p>
            </div>

            <span class="text-xs text-slate-500">
              Mentor: <strong class="text-[#0A3622]">{{ mentorName() }}</strong>
            </span>
          </div>

          <div class="mt-5 space-y-4 text-sm leading-relaxed text-slate-700">
            <p>{{ step.contentMarkdown }}</p>

            @if (step.stepKey === 'step-6-technical' && step6Details(); as tech) {
              <div class="space-y-4 rounded-[12px] border border-[#E2E8E5] bg-[#F6F8F7] p-4">
                <div class="grid gap-3 sm:grid-cols-3 text-xs">
                  <div>
                    <div class="font-semibold text-slate-500">Produkt</div>
                    <div class="mt-0.5 font-medium text-[#0A3622]">{{ tech.product }}</div>
                  </div>
                  <div>
                    <div class="font-semibold text-slate-500">Komponente</div>
                    <div class="mt-0.5 font-medium text-[#0A3622]">{{ tech.component }}</div>
                  </div>
                  <div>
                    <div class="font-semibold text-slate-500">Feature</div>
                    <div class="mt-0.5 font-medium text-[#0A3622]">{{ tech.feature }}</div>
                  </div>
                </div>

                @if (tech.codeReferences.length > 0) {
                  <div>
                    <div class="text-xs font-semibold text-[#0A3622]">Verifizierte Code-Referenzen</div>
                    @for (codeRef of tech.codeReferences; track codeRef.filePath) {
                      <div class="mt-2 rounded-lg border border-[#E2E8E5] bg-white p-3">
                        <div class="text-[11px] font-mono text-slate-500">
                          {{ codeRef.filePath }} ({{ codeRef.commitSha }} · L{{ codeRef.startLine }}-L{{ codeRef.endLine }})
                        </div>
                        <pre class="mt-1.5 overflow-x-auto rounded bg-slate-900 p-2.5 font-mono text-xs text-emerald-300"><code>{{ codeRef.codeSnippet }}</code></pre>
                      </div>
                    }
                  </div>
                }

                <div class="rounded-lg border border-[#E2E8E5] bg-white p-3 text-xs">
                  <div class="font-semibold text-[#0A3622]">Safe First Task: {{ tech.safeFirstTask.title }}</div>
                  <p class="mt-1 text-slate-600">{{ tech.safeFirstTask.description }}</p>
                  <code class="mt-1.5 inline-block rounded bg-[#E8F5E9] px-2 py-0.5 font-mono text-[#1B5E20]">
                    {{ tech.safeFirstTask.verificationCommand }}
                  </code>
                </div>
              </div>
            }
          </div>

          <div class="mt-6 flex items-center justify-between border-t border-[#E2E8E5] pt-4">
            <span class="text-xs text-slate-500">
              Status:
              <strong class="text-[#1B5E20]">
                {{ step.state === 'Completed' ? 'Abgeschlossen' : 'Aktiv' }}
              </strong>
            </span>

            <div class="flex items-center gap-2.5">
              <button
                type="button"
                (click)="markCurrentAsReadAndAdvance()"
                class="rounded-[10px] border border-[#E2E8E5] bg-white px-4 py-2 text-xs font-medium text-[#0A3622] hover:bg-[#F6F8F7]"
              >
                Als gelesen markieren
              </button>
              <button
                type="button"
                (click)="markCurrentAsReadAndAdvance()"
                class="rounded-[10px] bg-[#0D5C2E] px-4 py-2 text-xs font-medium text-white transition hover:bg-[#094221]"
              >
                Weiter &gt;
              </button>
            </div>
          </div>
        }
      </section>
    </div>
  `,
})
export class OnboardingJourneyComponent implements OnInit {
  private readonly service = inject(JourneyService);

  private readonly journey = signal<MyJourneyView | null>(null);
  readonly selectedStepKey = signal<string>('step-1-company');
  readonly step6Details = signal<TechnicalIntroDetails | null>(null);

  readonly steps = computed<JourneyStepView[]>(() => this.journey()?.steps ?? []);
  readonly completedCount = computed(() => this.journey()?.completedCount ?? 0);
  readonly totalSteps = computed(() => this.journey()?.totalSteps ?? 7);
  readonly mentorName = computed(() => this.journey()?.mentorName ?? 'Alex Gruber');

  readonly activeStep = computed<JourneyStepView | null>(
    () => this.steps().find((s) => s.stepKey === this.selectedStepKey()) ?? this.steps()[0] ?? null,
  );

  ngOnInit(): void {
    this.loadJourney();
  }

  selectStep(stepKey: string): void {
    const target = this.steps().find((s) => s.stepKey === stepKey);
    if (!target || target.state === 'Locked') {
      return;
    }

    this.selectedStepKey.set(target.stepKey);
    this.service.currentStepScope.set(target.stepKey);

    if (target.stepKey === 'step-6-technical' && !this.step6Details()) {
      this.loadStep6Details();
    }
  }

  markCurrentAsReadAndAdvance(): void {
    const current = this.activeStep();
    if (!current || current.state === 'Locked') {
      return;
    }

    this.service.completeStep(current.stepKey).subscribe({
      next: (res) => {
        this.loadJourney(res.unlockedNextStepKey ?? current.stepKey);
      },
    });
  }

  protected stepButtonClasses(step: JourneyStepView): string {
    const isSelected = step.stepKey === this.selectedStepKey();
    if (step.state === 'Locked') {
      return 'flex w-full cursor-not-allowed items-center gap-2.5 rounded-[10px] border border-transparent px-3 py-2 text-slate-400 opacity-60';
    }
    if (isSelected) {
      return 'flex w-full items-center gap-2.5 rounded-[10px] border border-[#2E8B3E] bg-[#E8F5E9] px-3 py-2 text-[#0A3622]';
    }
    return 'flex w-full items-center gap-2.5 rounded-[10px] border border-transparent px-3 py-2 text-slate-700 hover:bg-[#F6F8F7]';
  }

  protected stepIndexBadgeClasses(step: JourneyStepView): string {
    if (step.state === 'Completed') {
      return 'flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-[#2E8B3E] text-xs font-bold text-white';
    }
    if (step.state === 'Active') {
      return 'flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-[#0D5C2E] text-xs font-bold text-white';
    }
    return 'flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-slate-200 text-xs font-semibold text-slate-500';
  }

  private loadJourney(preferredStepKey?: string): void {
    this.service.getCurrentJourney().subscribe({
      next: (view) => {
        this.journey.set(view);
        const preferred = preferredStepKey
          ? view.steps.find((s) => s.stepKey === preferredStepKey && s.state !== 'Locked')
          : undefined;
        const nextActive =
          preferred ??
          view.steps.find((s) => s.state === 'Active') ??
          view.steps[view.steps.length - 1];

        if (nextActive) {
          this.selectedStepKey.set(nextActive.stepKey);
          this.service.currentStepScope.set(nextActive.stepKey);
          if (nextActive.stepKey === 'step-6-technical') {
            this.loadStep6Details();
          }
        }
      },
    });
  }

  private loadStep6Details(): void {
    this.service.getStep6Details().subscribe({
      next: (details) => this.step6Details.set(details),
    });
  }
}
