export type DemoPersonaId = 'max-behzadi' | 'alex-gruber' | 'michael-gruber';

export interface DemoPersona {
  id: DemoPersonaId;
  name: string;
  initials: string;
  roleLabel: string;
  defaultRoute: string;
}

export const DEMO_PERSONAS: readonly DemoPersona[] = [
  {
    id: 'max-behzadi',
    name: 'Max Behzadi',
    initials: 'MB',
    roleLabel: 'New Hire · Engineering',
    defaultRoute: '/journey',
  },
  {
    id: 'alex-gruber',
    name: 'Alex Gruber',
    initials: 'AG',
    roleLabel: 'Senior Engineer · SME',
    defaultRoute: '/knowledge',
  },
  {
    id: 'michael-gruber',
    name: 'Michael Gruber',
    initials: 'MG',
    roleLabel: 'People Manager · Admin',
    defaultRoute: '/management',
  },
];
