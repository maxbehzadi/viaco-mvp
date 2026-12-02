import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DemoSessionStateService } from '../../core/demo/demo-session-state.service';
import {
  ManagementHubService,
  ManagementMetrics,
  OnboardingEmployeeDetail,
} from './management-hub.service';

export type OnboardingStatusFilter = 'Alle' | 'Aktiv' | 'Abgeschlossen';

@Component({
  selector: 'app-management-hub',
  standalone: true,
  template: `
    <div class="grid gap-6 xl:grid-cols-[minmax(0,1fr)_370px]">
      <!-- Main Management Workspace -->
      <div class="space-y-6">
        <header class="flex flex-wrap items-center justify-between gap-4">
          <div>
            <span class="inline-flex rounded-full bg-[#E8F5E9] px-3 py-1 text-xs font-medium text-[#1B5E20]">
              VIACO Hub
            </span>
            <h1 class="mt-2 text-2xl font-semibold text-[#0A3622]">Onboarding Hub</h1>
            <p class="mt-1 text-sm text-slate-600">
              Einarbeitungsstatus, Zuweisungen und Zugriffsverwaltung im Überblick.
            </p>
          </div>

          <button
            type="button"
            (click)="toggleCreateModal()"
            class="rounded-[10px] bg-[#0D5C2E] px-4 py-2.5 text-xs font-medium text-white transition hover:bg-[#094221]"
          >
            + Neue Person hinzufügen
          </button>
        </header>

        <!-- KPI Summary Strip -->
        <div class="grid gap-4 sm:grid-cols-3">
          <div class="rounded-[12px] border border-[#E2E8E5] bg-white p-4 shadow-xs">
            <div class="flex items-center justify-between">
              <span class="text-xs font-medium text-slate-500">Aktiv</span>
              <span class="rounded-full bg-[#E8F5E9] px-2 py-0.5 text-[11px] font-semibold text-[#1B5E20]">
                Live
              </span>
            </div>
            <div class="mt-2 text-2xl font-bold text-[#0A3622]">{{ metrics().aktiv }}</div>
          </div>

          <div class="rounded-[12px] border border-[#E2E8E5] bg-white p-4 shadow-xs">
            <div class="flex items-center justify-between">
              <span class="text-xs font-medium text-slate-500">Diese Woche</span>
              <span class="rounded-full bg-[#E8F5E9] px-2 py-0.5 text-[11px] font-semibold text-[#1B5E20]">
                Events
              </span>
            </div>
            <div class="mt-2 text-2xl font-bold text-[#0A3622]">{{ metrics().dieseWoche }}</div>
          </div>

          <div class="rounded-[12px] border border-[#E2E8E5] bg-white p-4 shadow-xs">
            <div class="flex items-center justify-between">
              <span class="text-xs font-medium text-slate-500">Abschlussquote</span>
              <span class="rounded-full bg-[#E8F5E9] px-2 py-0.5 text-[11px] font-semibold text-[#1B5E20]">
                %
              </span>
            </div>
            <div class="mt-2 text-2xl font-bold text-[#0A3622]">
              {{ metrics().abschlussquote }}%
            </div>
          </div>
        </div>

        <!-- Employee Table -->
        <section class="rounded-[12px] border border-[#E2E8E5] bg-white p-5 shadow-xs">
          <div class="flex flex-wrap items-center justify-between gap-3 border-b border-[#E2E8E5] pb-4">
            <h2 class="text-base font-semibold text-[#0A3622]">Mitarbeiter im Onboarding</h2>

            <div class="flex gap-1.5 rounded-[10px] border border-[#E2E8E5] bg-[#F6F8F7] p-1">
              @for (filter of statusFilters; track filter) {
                <button
                  type="button"
                  (click)="setStatusFilter(filter)"
                  [class]="
                    statusFilter() === filter
                      ? 'rounded-lg bg-[#0D5C2E] px-3 py-1 text-xs font-medium text-white'
                      : 'rounded-lg px-3 py-1 text-xs font-medium text-slate-600 hover:text-[#0A3622]'
                  "
                >
                  {{ filter }}
                </button>
              }
            </div>
          </div>

          <div class="mt-4 overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead>
                <tr class="border-b border-[#E2E8E5] text-slate-500">
                  <th class="py-2.5 font-semibold">Person</th>
                  <th class="py-2.5 font-semibold">Rolle / Team</th>
                  <th class="py-2.5 font-semibold">Mentor</th>
                  <th class="py-2.5 font-semibold">Fortschritt</th>
                  <th class="py-2.5 font-semibold">Status</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-[#E2E8E5]">
                @for (emp of filteredEmployees(); track emp.assignmentId) {
                  <tr
                    (click)="selectEmployee(emp.assignmentId)"
                    [class]="
                      selectedEmployee()?.assignmentId === emp.assignmentId
                        ? 'cursor-pointer bg-[#E8F5E9]/50'
                        : 'cursor-pointer hover:bg-[#F6F8F7]'
                    "
                  >
                    <td class="py-3 font-medium text-[#0A3622]">{{ emp.employeeName }}</td>
                    <td class="py-3 text-slate-600">{{ emp.roleKey }} · {{ emp.teamKey }}</td>
                    <td class="py-3 text-slate-600">{{ emp.mentorName }}</td>
                    <td class="py-3 font-medium text-[#1B5E20]">
                      {{ emp.completedCount }} / {{ emp.totalSteps }}
                    </td>
                    <td class="py-3">
                      <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
                        {{ emp.status }}
                      </span>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      </div>

      <!-- Right Employee Inspector Panel -->
      <aside class="rounded-[12px] border border-[#E2E8E5] bg-white p-5 shadow-xs">
        @if (selectedEmployee(); as emp) {
          <div class="border-b border-[#E2E8E5] pb-4">
            <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-medium text-[#1B5E20]">
              {{ emp.status }}
            </span>
            <h2 class="mt-2 text-lg font-semibold text-[#0A3622]">{{ emp.employeeName }}</h2>
            <p class="text-xs text-slate-500">{{ emp.roleKey }} · {{ emp.teamKey }}</p>
          </div>

          <dl class="mt-4 grid grid-cols-3 gap-2 border-b border-[#E2E8E5] pb-4 text-xs">
            <div>
              <dt class="text-slate-500">Journey-Start</dt>
              <dd class="mt-0.5 font-medium text-[#0A3622]">{{ formatDate(emp.journeyStart) }}</dd>
            </div>
            <div>
              <dt class="text-slate-500">Mentor</dt>
              <dd class="mt-0.5 font-medium text-[#0A3622]">{{ emp.mentorName }}</dd>
            </div>
            <div>
              <dt class="text-slate-500">Standort</dt>
              <dd class="mt-0.5 font-medium text-[#0A3622]">{{ emp.standort }}</dd>
            </div>
          </dl>

          <!-- 7-Step Checklist -->
          <div class="mt-4">
            <h3 class="text-xs font-semibold text-[#0A3622]">
              Onboarding-Schritte ({{ emp.completedCount }} von {{ emp.totalSteps }} abgeschlossen)
            </h3>
            <ul class="mt-2.5 space-y-1.5 text-xs">
              @for (step of emp.checklist; track step.stepKey) {
                <li class="flex items-center justify-between rounded-lg bg-[#F6F8F7] px-2.5 py-1.5">
                  <span class="text-slate-700">{{ step.orderIndex }}. {{ step.title }}</span>
                  <span
                    [class]="
                      step.completed
                        ? 'font-semibold text-[#1B5E20]'
                        : 'text-slate-400'
                    "
                  >
                    {{ step.completed ? '✓' : '○' }}
                  </span>
                </li>
              }
            </ul>
          </div>

          <!-- Qualitative Indicators (Progress Bars) -->
          <div class="mt-5 border-t border-[#E2E8E5] pt-4">
            <h3 class="text-xs font-semibold text-[#0A3622]">Qualitative Fortschrittsindikatoren</h3>
            <div class="mt-3 space-y-3">
              @for (ind of emp.qualitativeIndicators; track ind.label) {
                <div class="text-xs">
                  <div class="flex justify-between text-slate-600">
                    <span>{{ ind.label }}</span>
                    <span class="font-semibold text-[#1B5E20]">{{ ind.percent }}%</span>
                  </div>
                  <div class="mt-1 h-2 w-full overflow-hidden rounded-full bg-[#E8F5E9]">
                    <div
                      class="h-full rounded-full bg-[#2E8B3E]"
                      [style.width.%]="ind.percent"
                    ></div>
                  </div>
                </div>
              }
            </div>
          </div>

          <!-- Access Grants -->
          @if (emp.activeAccessGrants.length > 0) {
            <div class="mt-5 border-t border-[#E2E8E5] pt-4">
              <h3 class="text-xs font-semibold text-[#0A3622]">Zugriffsverwaltung</h3>
              <div class="mt-2 flex flex-wrap gap-1.5">
                @for (grant of emp.activeAccessGrants; track grant) {
                  <span class="rounded-full bg-[#E8F5E9] px-2.5 py-0.5 text-[11px] font-mono text-[#1B5E20]">
                    {{ grant }}
                  </span>
                }
              </div>
            </div>
          }
        }
      </aside>
    </div>
  `,
})
export class ManagementHubComponent implements OnInit {
  private readonly service = inject(ManagementHubService);
  private readonly session = inject(DemoSessionStateService);

  readonly statusFilters: readonly OnboardingStatusFilter[] = ['Alle', 'Aktiv', 'Abgeschlossen'];
  readonly metrics = signal<ManagementMetrics>({
    aktiv: 0,
    dieseWoche: 0,
    abschlussquote: 0,
    totalOnboardings: 0,
    computedAtUtc: '',
  });
  readonly employees = signal<OnboardingEmployeeDetail[]>([]);
  readonly statusFilter = signal<OnboardingStatusFilter>('Alle');
  readonly selectedAssignmentId = signal<string | null>(null);
  readonly createModalOpen = signal(false);

  readonly filteredEmployees = computed(() => {
    const filter = this.statusFilter();
    const all = this.employees();
    if (filter === 'Alle') {
      return all;
    }

    return all.filter((e) => e.status === filter);
  });

  readonly selectedEmployee = computed<OnboardingEmployeeDetail | null>(() => {
    const id = this.selectedAssignmentId();
    const list = this.employees();
    if (list.length === 0) {
      return null;
    }

    return list.find((e) => e.assignmentId === id) ?? list[0];
  });

  ngOnInit(): void {
    if (this.session.activePersona().id !== 'michael-gruber') {
      this.session.selectPersona('michael-gruber');
    }

    this.service.getMetrics().subscribe({
      next: (m) => this.metrics.set(m),
    });

    this.service.getOnboardings().subscribe({
      next: (list) => {
        this.employees.set(list);
        const maxBehzadi = list.find((e) => e.employeeName === 'Max Behzadi') ?? list[0];
        if (maxBehzadi) {
          this.selectedAssignmentId.set(maxBehzadi.assignmentId);
        }
      },
    });
  }

  setStatusFilter(filter: OnboardingStatusFilter): void {
    this.statusFilter.set(filter);
  }

  selectEmployee(assignmentId: string): void {
    this.selectedAssignmentId.set(assignmentId);
  }

  toggleCreateModal(): void {
    this.createModalOpen.update((v) => !v);
  }

  protected formatDate(iso: string): string {
    if (!iso) return '—';
    return iso.slice(0, 10);
  }
}
