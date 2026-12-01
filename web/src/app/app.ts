import { Component, computed, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { DEMO_PERSONAS, DemoPersona, DemoPersonaId } from './core/demo/demo-persona.model';

interface NavItem {
  label: string;
  route: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly navItems: readonly NavItem[] = [
    { label: 'Onboarding Journey', route: '/journey' },
    { label: 'Wissenshub', route: '/knowledge' },
    { label: 'Onboarding Hub', route: '/management' },
  ];

  protected readonly personas: readonly DemoPersona[] = DEMO_PERSONAS;
  private readonly activePersonaId = signal<DemoPersonaId>('max-behzadi');

  readonly activePersona = computed<DemoPersona>(
    () => this.personas.find((p) => p.id === this.activePersonaId()) ?? this.personas[0],
  );

  selectPersona(personaId: DemoPersonaId): void {
    this.activePersonaId.set(personaId);
  }

  protected onPersonaChange(event: Event): void {
    const select = event.target as HTMLSelectElement | null;
    const value = select?.value as DemoPersonaId | undefined;
    if (value && this.personas.some((p) => p.id === value)) {
      this.selectPersona(value);
    }
  }
}
