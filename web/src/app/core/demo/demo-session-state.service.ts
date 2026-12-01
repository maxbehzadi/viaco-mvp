import { Injectable, computed, signal } from '@angular/core';
import { DEMO_PERSONAS, DemoPersona, DemoPersonaId } from './demo-persona.model';

export const DEFAULT_VIACO_TENANT_ID = '11111111-1111-1111-1111-111111111111';

@Injectable({ providedIn: 'root' })
export class DemoSessionStateService {
  readonly personas: readonly DemoPersona[] = DEMO_PERSONAS;
  private readonly activePersonaId = signal<DemoPersonaId>('max-behzadi');

  readonly activePersona = computed<DemoPersona>(
    () => this.personas.find((p) => p.id === this.activePersonaId()) ?? this.personas[0],
  );

  readonly authToken = computed<string>(
    () => `demo:${this.activePersona().id}:${DEFAULT_VIACO_TENANT_ID}`,
  );

  selectPersona(personaId: DemoPersonaId): void {
    this.activePersonaId.set(personaId);
  }
}
