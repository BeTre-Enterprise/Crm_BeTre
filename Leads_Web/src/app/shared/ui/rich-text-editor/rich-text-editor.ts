import { AfterViewInit, Component, ElementRef, forwardRef, Input, ViewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

import { sanitizeRichHtml } from '../rich-content/rich-html-sanitizer';

@Component({
  selector: 'app-rich-text-editor',
  templateUrl: './rich-text-editor.html',
  styleUrl: './rich-text-editor.scss',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => RichTextEditor),
      multi: true,
    },
  ],
})
export class RichTextEditor implements ControlValueAccessor, AfterViewInit {
  @Input() id = '';
  @Input() placeholder = 'Escreva o conteúdo da seção...';
  @ViewChild('editor') private editor?: ElementRef<HTMLDivElement>;

  protected value = '';
  protected disabled = false;
  protected hasTableSelection = false;
  private onChange: (value: string) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  ngAfterViewInit(): void {
    this.renderValue();
  }

  writeValue(value: string | null): void {
    this.value = value ?? '';
    this.renderValue();
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled = disabled;
  }

  protected sync(): void {
    const editor = this.editor?.nativeElement;
    if (!editor) return;
    this.value = sanitizeRichHtml(editor.innerHTML);
    if (editor.innerHTML !== this.value) editor.innerHTML = this.value;
    this.onChange(this.value);
    this.captureTableSelection();
  }

  protected touch(): void {
    this.onTouched();
  }

  protected command(command: string, value?: string): void {
    if (this.disabled) return;
    this.focus();
    document.execCommand(command, false, value);
    this.sync();
  }

  protected insertHeading(): void {
    this.command('formatBlock', 'h3');
  }

  protected insertTable(): void {
    this.insertHtml(
      '<table><tbody><tr><th>Coluna 1</th><th>Coluna 2</th></tr><tr><td>Valor 1</td><td>Valor 2</td></tr></tbody></table><p><br></p>',
    );
  }

  protected addRow(): void {
    const cell = this.currentCell();
    const row = cell?.parentElement;
    if (!row) return;
    const newRow = row.cloneNode(true) as HTMLTableRowElement;
    Array.from(newRow.cells).forEach((item) => (item.innerHTML = '<br>'));
    row.after(newRow);
    this.sync();
  }

  protected removeRow(): void {
    const cell = this.currentCell();
    const row = cell?.parentElement;
    const body = row?.parentElement;
    if (!row || !body || body.children.length <= 1) return;
    row.remove();
    this.sync();
  }

  protected addColumn(): void {
    const cell = this.currentCell();
    const table = cell?.closest('table');
    if (!cell || !table) return;
    const index = cell.cellIndex + 1;
    Array.from(table.rows).forEach((row, rowIndex) => {
      const nextCell = rowIndex === 0 ? document.createElement('th') : document.createElement('td');
      nextCell.innerHTML = rowIndex === 0 ? 'Nova coluna' : '<br>';
      row.insertBefore(nextCell, row.cells[index] ?? null);
    });
    this.sync();
  }

  protected removeColumn(): void {
    const cell = this.currentCell();
    const table = cell?.closest('table');
    if (!cell || !table || table.rows[0]?.cells.length <= 1) return;
    const index = cell.cellIndex;
    Array.from(table.rows).forEach((row) => row.cells[index]?.remove());
    this.sync();
  }

  protected captureTableSelection(): void {
    this.hasTableSelection = Boolean(this.currentCell());
  }

  private insertHtml(html: string): void {
    if (this.disabled) return;
    this.focus();
    document.execCommand('insertHTML', false, html);
    this.sync();
  }

  private currentCell(): HTMLTableCellElement | null {
    const selection = document.getSelection();
    const node = selection?.anchorNode;
    if (!node) return null;
    const element =
      node.nodeType === Node.ELEMENT_NODE
        ? (node as Element)
        : node.parentNode instanceof Element
          ? node.parentNode
          : null;
    return (element?.closest('td, th') as HTMLTableCellElement | null) ?? null;
  }

  private focus(): void {
    this.editor?.nativeElement.focus();
  }

  private renderValue(): void {
    const editor = this.editor?.nativeElement;
    if (!editor || editor.innerHTML === this.value) return;
    editor.innerHTML = sanitizeRichHtml(this.value);
  }
}
