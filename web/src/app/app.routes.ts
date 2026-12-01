import { Routes } from '@angular/router';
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
    component: ModulePlaceholderComponent,
    data: {
      badge: 'VIACO Journey',
      title: 'Onboarding Journey',
      subtitle: 'Strukturierte 7-Schritte-Einarbeitung mit kontextbezogenem VIACO AI Mentor.',
    },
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
