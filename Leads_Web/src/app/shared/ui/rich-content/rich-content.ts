import { Component, Input, ViewEncapsulation } from '@angular/core';

import { sanitizeRichHtml } from './rich-html-sanitizer';

@Component({
  selector: 'app-rich-content',
  template: '<div class="rich-content" [innerHTML]="html"></div>',
  styleUrl: './rich-content.scss',
  encapsulation: ViewEncapsulation.None,
})
export class RichContent {
  protected html = '';

  @Input() set content(value: string | null | undefined) {
    this.html = renderRichContent(value ?? '');
  }
}

function escapeHtml(value: string): string {
  return value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#039;');
}

function inline(value: string): string {
  return escapeHtml(value)
    .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
    .replace(/(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)/g, '<em>$1</em>');
}

function renderRichContent(value: string): string {
  const trimmed = value.trim();
  if (!trimmed) return '';
  if (looksLikeHtml(trimmed)) return sanitizeRichHtml(trimmed);

  const lines = value.split(/\r?\n/);
  const blocks: string[] = [];
  for (let index = 0; index < lines.length; ) {
    const line = lines[index].trim();
    if (!line) {
      index++;
      continue;
    }
    if (line.startsWith('|') && lines[index + 1]?.includes('---')) {
      const rows: string[][] = [];
      rows.push(
        line
          .split('|')
          .map((cell) => cell.trim())
          .filter(Boolean),
      );
      index += 2;
      while (index < lines.length && lines[index].trim().startsWith('|')) {
        rows.push(
          lines[index]
            .split('|')
            .map((cell) => cell.trim())
            .filter(Boolean),
        );
        index++;
      }
      blocks.push(
        `<div class="rich-content__table"><table>${rows
          .map(
            (row, rowIndex) =>
              `<tr>${row.map((cell) => `<${rowIndex ? 'td' : 'th'}>${inline(cell)}</${rowIndex ? 'td' : 'th'}>`).join('')}</tr>`,
          )
          .join('')}</table></div>`,
      );
      continue;
    }
    if (/^[-*]\s+/.test(line) || /^\d+\.\s+/.test(line)) {
      const ordered = /^\d+\.\s+/.test(line);
      const items: string[] = [];
      while (
        index < lines.length &&
        (ordered ? /^\d+\.\s+/.test(lines[index].trim()) : /^[-*]\s+/.test(lines[index].trim()))
      ) {
        items.push(inline(lines[index].trim().replace(ordered ? /^\d+\.\s+/ : /^[-*]\s+/, '')));
        index++;
      }
      blocks.push(
        `<${ordered ? 'ol' : 'ul'}>${items.map((item) => `<li>${item}</li>`).join('')}</${ordered ? 'ol' : 'ul'}>`,
      );
      continue;
    }
    if (line.startsWith('## ')) {
      blocks.push(`<h4>${inline(line.slice(3))}</h4>`);
      index++;
      continue;
    }
    blocks.push(`<p>${inline(line)}</p>`);
    index++;
  }
  return blocks.join('');
}

function looksLikeHtml(value: string): boolean {
  return /<\/?(p|div|br|strong|b|em|i|u|h[1-6]|ul|ol|li|table|thead|tbody|tr|th|td)\b/i.test(value);
}
