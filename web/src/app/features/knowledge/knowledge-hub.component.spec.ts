import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { KnowledgeHubComponent } from './knowledge-hub.component';

describe('KnowledgeHubComponent (VIACO Wissenshub)', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [KnowledgeHubComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should render German Wissenshub header and toggle between Texteingabe and Sprachaufnahme', () => {
    const fixture = TestBed.createComponent(KnowledgeHubComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Erfahrung erfassen');
    expect(el.textContent).toContain('Wissensdatenbank');
    expect(component.captureMode()).toBe('text');

    component.setCaptureMode('voice');
    fixture.detectChanges();

    expect(component.captureMode()).toBe('voice');
    expect(el.textContent).toContain('Sprachaufnahme');
    expect(el.textContent).toContain('DSGVO-Einwilligung');
  });

  it('should require GDPR consent before recording, track timer, and allow editing transcript', () => {
    const fixture = TestBed.createComponent(KnowledgeHubComponent);
    const component = fixture.componentInstance;
    component.setCaptureMode('voice');
    fixture.detectChanges();

    // Without consent, recording cannot start
    component.startRecording();
    expect(component.voiceStage()).toBe('idle');
    expect(component.consentError()).toContain('Einwilligung');

    // Grant consent and record
    component.setVoiceConsent(true);
    component.startRecording();
    expect(component.voiceStage()).toBe('recording');

    component.tickTimer();
    component.tickTimer();
    expect(component.recordingSeconds()).toBe(2);

    component.stopRecording();
    fixture.detectChanges();

    expect(component.voiceStage()).toBe('transcribed');
    expect(component.transcriptText().length).toBeGreaterThan(10);

    component.updateTranscript('PostgreSQL Lock-Timeout auf 2000ms gesetzt und Retry-Backoff ergänzt.');
    fixture.detectChanges();

    expect(component.transcriptText()).toContain('Lock-Timeout');
  });

  it('should render Erkannte Erkenntnis bestätigen card and support Bearbeiten and Bestätigen transitions', () => {
    const fixture = TestBed.createComponent(KnowledgeHubComponent);
    const component = fixture.componentInstance;
    component.updateTranscript('Problem: Checkout Timeout. Lösung: Hikari Pool Size von 10 auf 32 erhöhen.');
    component.submitExperience();

    // Expect backend capture/extract flow or offline fallback if mocked
    const capReq = httpMock.expectOne('/api/v1/captures');
    capReq.flush({ captureId: 'cap-1', proposalId: 'prop-1', state: 'DRAFT', createdNew: true });

    const trReq = httpMock.expectOne('/api/v1/captures/cap-1/transcript');
    trReq.flush({ captureId: 'cap-1', proposalId: 'prop-1', state: 'SUBMITTED' });

    const extReq = httpMock.expectOne('/api/v1/captures/cap-1/extract');
    extReq.flush({
      captureId: 'cap-1',
      proposalId: 'prop-1',
      state: 'TRIAGED',
      problem: 'Checkout Timeout bei Lastspitzen',
      context: 'prod-viaco-platform / feat-checkout',
      rootCause: 'Connection pool exhaustion',
      solution: 'Hikari Pool Size auf 32 erhöhen',
      productKey: 'prod-viaco-platform',
      featureKey: 'feat-checkout',
      evidenceSpans: [{ evidenceId: 'ev-1', sourceUri: 'capture://cap-1', startOffset: 0, endOffset: 30, excerpt: 'Checkout' }],
      confidenceScore: 0.9,
      riskLevel: 'Medium',
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Erkannte Erkenntnis bestätigen');
    expect(el.textContent).toContain('Checkout Timeout bei Lastspitzen');
    expect(el.textContent).toContain('Hikari Pool Size auf 32 erhöhen');
    expect(el.textContent).toContain('Problem');
    expect(el.textContent).toContain('Lösung');
    expect(el.textContent).toContain('Datum');
    expect(el.textContent).toContain('Mitarbeiter');

    component.toggleEditMode();
    expect(component.isEditingInsight()).toBe(true);
    component.updateInsightSolution('Hikari Pool Size auf 48 erhöhen');

    component.confirmInsight();
    const appReq = httpMock.expectOne('/api/v1/knowledge/proposals/prop-1/approve');
    appReq.flush({ proposalId: 'prop-1', revisionId: 'rev-1', knowledgeUnitId: 'ku-1', revisionNo: 1, status: 'PUBLISHED' });

    fixture.detectChanges();
    expect(component.insightStatus()).toBe('CONFIRMED');
  });
});
