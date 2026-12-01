import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-module-placeholder',
  standalone: true,
  template: `
    <section
      class="rounded-[12px] border border-[#E2E8E5] bg-white p-6 shadow-xs"
      data-testid="module-placeholder"
    >
      <span
        class="inline-flex items-center rounded-full bg-[#E8F5E9] px-3 py-1 text-xs font-medium text-[#1B5E20]"
      >
        {{ badge }}
      </span>
      <h1 class="mt-3 text-2xl font-semibold text-[#0A3622]">{{ title }}</h1>
      <p class="mt-2 text-sm text-slate-600">{{ subtitle }}</p>
    </section>
  `,
})
export class ModulePlaceholderComponent {
  private readonly route = inject(ActivatedRoute);

  protected readonly title = (this.route.snapshot.data['title'] as string) ?? 'VIACO';
  protected readonly subtitle =
    (this.route.snapshot.data['subtitle'] as string) ?? 'Modul-Grundgerüst bereit.';
  protected readonly badge = (this.route.snapshot.data['badge'] as string) ?? 'Web MVP';
}
