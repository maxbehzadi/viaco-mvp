import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ViacoAiMentorComponent } from './viaco-ai-mentor.component';

describe('ViacoAiMentorComponent (VIACO AI Right Panel)', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ViacoAiMentorComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should render VIACO AI header, mentor subtitle, and input placeholder', () => {
    const fixture = TestBed.createComponent(ViacoAiMentorComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('VIACO AI');
    expect(el.textContent).toContain('Dein persönlicher Onboarding-Mentor');
    const input = el.querySelector('input[placeholder="Stelle eine Frage ..."]');
    expect(input).not.toBeNull();
  });

  it('should display clickable Quelle citation drawer and superseded fact warning', () => {
    const fixture = TestBed.createComponent(ViacoAiMentorComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.questionInput.set('Wie funktioniert ExecuteWithAdvisoryLockAsync?');
    component.sendQuestion();

    const req = httpMock.expectOne('/api/v1/journey/mentor/ask');
    expect(req.request.method).toBe('POST');
    req.flush({
      status: 'ANSWERED',
      answer: 'Nutze ExecuteWithAdvisoryLockAsync mit Timeout 2000ms [rev-99:capture://101:L10-L24].',
      citations: [
        {
          revisionId: 'rev-99',
          sourceUri: 'capture://101',
          lineRange: 'L10-L24',
          title: 'Advisory Lock Pattern',
          isSupersededWarning: true,
        },
      ],
      suggestedKnowledgeGap: null,
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Quelle:');
    expect(el.textContent).toContain('Advisory Lock Pattern');

    component.selectCitation(component.messages()[1].citations[0]);
    fixture.detectChanges();

    expect(component.selectedCitation()?.revisionId).toBe('rev-99');
    expect(el.textContent).toContain('Veralteter Stand');
    expect(el.textContent).toContain('capture://101');
  });

  it('should show insufficient evidence notice when mentor abstains', () => {
    const fixture = TestBed.createComponent(ViacoAiMentorComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.questionInput.set('Was ist geheimes Projekt X?');
    component.sendQuestion();

    const req = httpMock.expectOne('/api/v1/journey/mentor/ask');
    req.flush({
      status: 'INSUFFICIENT_EVIDENCE',
      answer: 'INSUFFICIENT_EVIDENCE',
      citations: [],
      suggestedKnowledgeGap: {
        stepKey: 'step-1-company',
        topic: 'Was ist geheimes Projekt X?',
      },
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Unzureichende Evidenz');
    expect(el.textContent).toContain('Wissenslücke');
  });
});
