import { Routes } from '@angular/router';
import { OnboardingJourneyComponent } from './features/journey/onboarding-journey.component';
import { KnowledgeHubComponent } from './features/knowledge/knowledge-hub.component';
import { ModulePlaceholderComponent } from './features/shell/module-placeholder.component';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'journey',
  },
  {
    path: 'journey',
    component: OnboardingJourneyComponent,
  },
  {
    path: 'knowledge',
    component: KnowledgeHubComponent,
  },
  {
    path: 'management',
    component: ModulePlaceholderComponent,
    data: {
      badge: 'VIACO Hub',
      title: 'Onboarding Hub',
      subtitle: 'Mitarbeiter im Onboarding verwalten, Fortschritt verfolgen und Zugriffe steuern.',
    },
  },
];
