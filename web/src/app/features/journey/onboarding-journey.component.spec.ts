import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OnboardingJourneyComponent } from './onboarding-journey.component';

function buildMockJourneyResponse(completedCount = 0) {
  const titles = [
    ['step-1-company', 'Über VIACO', '2018 – Heute', 'VIACO Unternehmensgeschichte und Mission.'],
    ['step-2-products', 'Produkte', 'Kernprodukte', 'VIACO Platform und Wissenshub Übersicht.'],
    ['step-3-partners', 'Partner', 'EU / DSGVO', 'EU Sovereign Cloud Partnerschaft.'],
    ['step-4-culture', 'Unternehmenskultur', 'Teamkultur', 'Review-Kultur & Wissensweitergabe.'],
    ['step-5-team-org', 'Team & Organisation', 'Organisation', 'Teams und Ansprechpartner.'],
    ['step-6-technical', 'Technische Einführung', 'Engineering', 'Architektur & Code-Referenzen.'],
    ['step-7-handoff', 'Abschluss', 'Heute', 'Bereitschafts-Checkliste & Übergabe.'],
  ] as const;

  return {
    assignmentId: 'assign-1',
    tenantId: '11111111-1111-1111-1111-111111111111',
    pinnedTemplateVersionNo: 1,
    roleKey: 'engineering-onboarding',
    mentorName: 'Alex Gruber',
    completedCount,
    totalSteps: 7,
    steps: titles.map(([stepKey, title, timelineBadge, content], index) => {
      const state =
        index < completedCount ? 'Completed' : index === completedCount ? 'Active' : 'Locked';
      return {
        stepId: `step-${index + 1}`,
        orderIndex: index + 1,
        stepKey,
        title,
        subtitle: `Schritt ${index + 1}`,
        timelineBadge,
        state,
        contentMarkdown: state === 'Locked' ? null : content,
      };
    }),
  };
}

describe('OnboardingJourneyComponent (VIACO Journey)', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OnboardingJourneyComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should render all 7 German steps and refuse navigation to locked future steps', () => {
    const fixture = TestBed.createComponent(OnboardingJourneyComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/v1/journey/current');
    req.flush(buildMockJourneyResponse(0));
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    for (const label of [
      'Über VIACO',
      'Produkte',
      'Partner',
      'Unternehmenskultur',
      'Team & Organisation',
      'Technische Einführung',
      'Abschluss',
    ]) {
      expect(el.textContent).toContain(label);
    }
    expect(el.textContent).toContain('2018 – Heute');
    expect(component.selectedStepKey()).toBe('step-1-company');

    // Locked step click must not reveal or switch away from active step
    component.selectStep('step-4-culture');
    fixture.detectChanges();
    expect(component.selectedStepKey()).toBe('step-1-company');
  });

  it('should mark step as read via Als gelesen markieren and advance with Weiter >', () => {
    const fixture = TestBed.createComponent(OnboardingJourneyComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/journey/current').flush(buildMockJourneyResponse(0));
    fixture.detectChanges();

    component.markCurrentAsReadAndAdvance();

    const completeReq = httpMock.expectOne('/api/v1/journey/steps/step-1-company/complete');
    expect(completeReq.request.method).toBe('POST');
    completeReq.flush({
      assignmentId: 'assign-1',
      completedStepKey: 'step-1-company',
      completedCount: 1,
      totalSteps: 7,
      unlockedNextStepKey: 'step-2-products',
    });

    httpMock.expectOne('/api/v1/journey/current').flush(buildMockJourneyResponse(1));
    fixture.detectChanges();

    expect(component.completedCount()).toBe(1);
    expect(component.selectedStepKey()).toBe('step-2-products');
    expect(component.activeStep()?.title).toBe('Produkte');
  });

  it('should render Step 6 technical details with untranslated code identifiers', () => {
    const fixture = TestBed.createComponent(OnboardingJourneyComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    httpMock.expectOne('/api/v1/journey/current').flush(buildMockJourneyResponse(5));
    const step6Req = httpMock.expectOne('/api/v1/journey/steps/step-6-technical/details');
    step6Req.flush({
      product: 'VIACO Platform',
      component: 'Modular Monolith',
      feature: 'ACL Retrieval',
      dependencies: ['PostgreSQL 16 (RLS)', 'Qdrant'],
      historicalBugs: [],
      codeReferences: [
        {
          filePath: 'web/src/app/features/journey/onboarding-journey.component.ts',
          commitSha: '979ba51',
          startLine: 18,
          endLine: 44,
          requiredAclGroup: 'repo:viaco-web',
          codeSnippet: 'readonly activeStep = computed(() => this.steps());',
        },
      ],
      safeFirstTask: {
        title: 'Unit Test prüfen',
        description: 'Stepper State verifizieren',
        targetFile: 'onboarding-journey.component.spec.ts',
        verificationCommand: 'npm --prefix web test -- --watch=false',
      },
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('VIACO Platform');
    expect(el.textContent).toContain('readonly activeStep = computed(() => this.steps());');
  });
});
