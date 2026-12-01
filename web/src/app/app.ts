import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { DemoPersona, DemoPersonaId } from './core/demo/demo-persona.model';
import { DemoSessionStateService } from './core/demo/demo-session-state.service';
import { ViacoAiMentorComponent } from './features/mentor/viaco-ai-mentor.component';

interface NavItem {
  label: string;
  route: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ViacoAiMentorComponent],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly session = inject(DemoSessionStateService);
  private readonly router = inject(Router);

  protected readonly navItems: readonly NavItem[] = [
    { label: 'Onboarding Journey', route: '/journey' },
    { label: 'Wissenshub', route: '/knowledge' },
    { label: 'Onboarding Hub', route: '/management' },
  ];

  protected readonly personas: readonly DemoPersona[] = this.session.personas;
  readonly activePersona = this.session.activePersona;

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  protected readonly showSharedContextPanel = computed(() => {
    const url = this.currentUrl();
    return !url.startsWith('/knowledge') && !url.startsWith('/management');
  });

  selectPersona(personaId: DemoPersonaId): void {
    this.session.selectPersona(personaId);
  }

  protected onPersonaChange(event: Event): void {
    const select = event.target as HTMLSelectElement | null;
    const value = select?.value as DemoPersonaId | undefined;
    if (value && this.personas.some((p) => p.id === value)) {
      this.selectPersona(value);
    }
  }
}
