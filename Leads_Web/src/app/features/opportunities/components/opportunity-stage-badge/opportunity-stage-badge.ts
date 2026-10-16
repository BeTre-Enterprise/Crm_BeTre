import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-opportunity-stage-badge',
  template: '<span class="opportunity-stage-badge">{{ stageName || "Sem etapa" }}</span>',
  styles: [
    '.opportunity-stage-badge{display:inline-flex;align-items:center;min-height:1.8rem;border:1px solid rgba(16,35,31,.12);border-radius:999px;background:#fbfdf8;color:#10231f;font-weight:800;font-size:.78rem;padding:0 .7rem;white-space:nowrap;}',
  ],
})
export class OpportunityStageBadge {
  @Input() stageName: string | null | undefined = null;
}
