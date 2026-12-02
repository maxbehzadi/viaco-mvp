import { Routes } from '@angular/router';
import { OnboardingJourneyComponent } from './features/journey/onboarding-journey.component';
import { KnowledgeHubComponent } from './features/knowledge/knowledge-hub.component';
import { ManagementHubComponent } from './features/management/management-hub.component';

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
    component: ManagementHubComponent,
  },
];
