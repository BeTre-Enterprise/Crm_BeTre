import { Component, Input } from '@angular/core';
import { Params, RouterLink } from '@angular/router';

@Component({
  selector: 'app-kpi-card',
  imports: [RouterLink],
  templateUrl: './kpi-card.html',
  styleUrl: './kpi-card.scss',
})
export class KpiCard {
  @Input({ required: true }) label!: string;
  @Input({ required: true }) value!: number | string;
  @Input() description = '';
  @Input() route: string | null = null;
  @Input() queryParams: Params | null = null;
  @Input() tone: 'default' | 'success' | 'warning' | 'danger' | 'info' = 'default';
  @Input() sparkline: readonly number[] | null = null;
  @Input() trend: string | null = null;

  protected sparklinePaths(): { area: string; line: string } | null {
    const data = this.sparkline;
    if (!data?.length || data.length < 2) return null;
    const W = 120,
      H = 32,
      PAD = 2;
    const min = Math.min(...data);
    const max = Math.max(...data);
    const range = max - min || 1;
    const xs = data.map((_, i) => (i / (data.length - 1)) * W);
    const ys = data.map((v) => PAD + (1 - (v - min) / range) * (H - PAD * 2));
    const pts = xs.map((x, i) => `${x.toFixed(1)},${ys[i].toFixed(1)}`);
    const line = `M ${pts.join(' L ')}`;
    const area = `${line} L ${W},${H} L 0,${H} Z`;
    return { area, line };
  }
}
