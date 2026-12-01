import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';

describe('App Shell (VIACO Web Skeleton)', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  it('should render the VIACO brand mark and all three core module navigation items in German', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('VIACO');
    expect(compiled.textContent).toContain('Onboarding Journey');
    expect(compiled.textContent).toContain('Wissenshub');
    expect(compiled.textContent).toContain('Onboarding Hub');
  });

  it('should default demo persona to Max Behzadi and switch persona via signal state', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();

    expect(app.activePersona().name).toBe('Max Behzadi');
    expect(app.activePersona().initials).toBe('MB');

    app.selectPersona('alex-gruber');
    fixture.detectChanges();

    expect(app.activePersona().name).toBe('Alex Gruber');
    expect(app.activePersona().initials).toBe('AG');

    app.selectPersona('michael-gruber');
    fixture.detectChanges();

    expect(app.activePersona().name).toBe('Michael Gruber');
    expect(app.activePersona().initials).toBe('MG');

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Michael Gruber');
    expect(compiled.textContent).toContain('MG');
  });

  it('should expose a 3-column layout shell with sidebar, main canvas, and contextual panel slots', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('aside[data-testid="viaco-sidebar"]')).not.toBeNull();
    expect(compiled.querySelector('main[data-testid="viaco-canvas"]')).not.toBeNull();
    expect(compiled.querySelector('aside[data-testid="viaco-context-panel"]')).not.toBeNull();
  });
});
