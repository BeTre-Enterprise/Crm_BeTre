import { Component, Input, signal } from '@angular/core';

import { formatAuditJson } from '../../models/audit-logs.models';

@Component({
  selector: 'app-json-viewer',
  templateUrl: './json-viewer.html',
  styleUrl: './json-viewer.scss',
})
export class JsonViewer {
  @Input() label = 'JSON';
  @Input() value: string | null | undefined = '';

  protected readonly expanded = signal(false);

  protected get hasValue(): boolean {
    return Boolean(this.formatted);
  }

  protected get formatted(): string {
    return formatAuditJson(this.value);
  }

  protected get preview(): string {
    const value = this.formatted;
    return value.length > 320 ? `${value.slice(0, 320)}...` : value;
  }

  protected toggle(): void {
    this.expanded.update((value) => !value);
  }
}
