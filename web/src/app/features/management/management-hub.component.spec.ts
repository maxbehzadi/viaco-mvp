import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ManagementHubComponent } from './management-hub.component';

const MOCK_METRICS = {
  aktiv: 1,
  dieseWoche: 4,
  abschlussquote: 50.0,
  totalOnboardings: 2,
  computedAtUtc: '2026-12-01T12:00:00Z',
};

const MOCK_ONBOARDINGS = [
  {
    assignmentId: 'assign-1',
    employeeUserId: 'emp-1',
    employeeName: 'Max Behzadi',
    roleKey: 'Software Engineer',
    teamKey: 'team-platform',
    mentorName: 'Alex Gruber',
    standort: 'Wien',
    journeyStart: '2026-11-18T09:00:00Z',
    completedCount: 4,
    totalSteps: 7,
    status: 'Aktiv',
    checklist: [
      { orderIndex: 1, stepKey: 'step-1-company', title: 'Über VIACO', completed: true },
      { orderIndex: 2, stepKey: 'step-2-products', title: 'Produkte', completed: true },
      { orderIndex: 3, stepKey: 'step-3-partners', title: 'Partner', completed: true },
      { orderIndex: 4, stepKey: 'step-4-culture', title: 'Unternehmenskultur', completed: true },
      { orderIndex: 5, stepKey: 'step-5-team-org', title: 'Team & Organisation', completed: false },
      { orderIndex: 6, stepKey: 'step-6-technical', title: 'Technische Einführung', completed: false },
      { orderIndex: 7, stepKey: 'step-7-handoff', title: 'Abschluss', completed: false },
    ],
    qualitativeIndicators: [
      { label: 'Unternehmens- & Produktbasis', percent: 100 },
      { label: 'Team- & Systemintegration', percent: 0 },
      { label: 'Übergabe-Bereitschaft', percent: 0 },
    ],
    activeAccessGrants: ['onboarding:general', 'team:platform'],
  },
  {
    assignmentId: 'assign-2',
    employeeUserId: 'emp-2',
    employeeName: 'Laura Klein',
    roleKey: 'Platform Engineer',
    teamKey: 'team-ai',
    mentorName: 'Michael Gruber',
    standort: 'Graz',
    journeyStart: '2026-11-01T09:00:00Z',
    completedCount: 7,
    totalSteps: 7,
    status: 'Abgeschlossen',
    checklist: [
      { orderIndex: 1, stepKey: 'step-1-company', title: 'Über VIACO', completed: true },
      { orderIndex: 2, stepKey: 'step-2-products', title: 'Produkte', completed: true },
      { orderIndex: 3, stepKey: 'step-3-partners', title: 'Partner', completed: true },
      { orderIndex: 4, stepKey: 'step-4-culture', title: 'Unternehmenskultur', completed: true },
      { orderIndex: 5, stepKey: 'step-5-team-org', title: 'Team & Organisation', completed: true },
      { orderIndex: 6, stepKey: 'step-6-technical', title: 'Technische Einführung', completed: true },
      { orderIndex: 7, stepKey: 'step-7-handoff', title: 'Abschluss', completed: true },
    ],
    qualitativeIndicators: [
      { label: 'Unternehmens- & Produktbasis', percent: 100 },
      { label: 'Team- & Systemintegration', percent: 100 },
      { label: 'Übergabe-Bereitschaft', percent: 100 },
    ],
    activeAccessGrants: ['team:ai'],
  },
];

describe('ManagementHubComponent (VIACO Hub)', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ManagementHubComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should render Onboarding Hub KPIs, table, and Max Behzadi right-hand inspector', () => {
    const fixture = TestBed.createComponent(ManagementHubComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/management/metrics').flush(MOCK_METRICS);
    httpMock.expectOne('/api/v1/management/onboardings').flush(MOCK_ONBOARDINGS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Onboarding Hub');
    expect(el.textContent).toContain('Mitarbeiter im Onboarding');
    expect(el.textContent).toContain('Aktiv');
    expect(el.textContent).toContain('Diese Woche');
    expect(el.textContent).toContain('Abschlussquote');
    expect(el.textContent).toContain('+ Neue Person hinzufügen');

    expect(component.selectedEmployee()?.employeeName).toBe('Max Behzadi');
    expect(el.textContent).toContain('Journey-Start');
    expect(el.textContent).toContain('Mentor');
    expect(el.textContent).toContain('Standort');
    expect(el.textContent).toContain('Onboarding-Schritte (4 von 7 abgeschlossen)');
    expect(el.textContent).toContain('Qualitative Fortschrittsindikatoren');
    expect(el.textContent).not.toContain('Motivation Score');
  });

  it('should filter employees by status and switch right-hand inspector selection', () => {
    const fixture = TestBed.createComponent(ManagementHubComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/management/metrics').flush(MOCK_METRICS);
    httpMock.expectOne('/api/v1/management/onboardings').flush(MOCK_ONBOARDINGS);
    fixture.detectChanges();

    component.setStatusFilter('Abgeschlossen');
    fixture.detectChanges();

    expect(component.filteredEmployees().length).toBe(1);
    expect(component.filteredEmployees()[0].employeeName).toBe('Laura Klein');

    component.selectEmployee('assign-2');
    fixture.detectChanges();
    expect(component.selectedEmployee()?.employeeName).toBe('Laura Klein');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Onboarding-Schritte (7 von 7 abgeschlossen)',
    );
  });
});
