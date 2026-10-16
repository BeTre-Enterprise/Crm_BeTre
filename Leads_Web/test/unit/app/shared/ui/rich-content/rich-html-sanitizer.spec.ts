import { sanitizeRichHtml } from '@shared/ui/rich-content/rich-html-sanitizer';

describe('sanitizeRichHtml', () => {
  it('keeps only the proposal formatting allowlist', () => {
    const result = sanitizeRichHtml(
      '<h3 onclick="alert(1)">Título</h3><table style="color:red"><tr><td>Valor</td></tr></table>',
    );

    expect(result).toBe('<h3>Título</h3><table><tbody><tr><td>Valor</td></tr></tbody></table>');
  });

  it('removes executable and embedded content', () => {
    const result = sanitizeRichHtml(
      '<p>Seguro</p><script>alert(1)</script><iframe src="https://example.test"></iframe><img src=x onerror=alert(1)>',
    );

    expect(result).toBe('<p>Seguro</p>');
  });

  it('removes event handlers, links, javascript urls and inline styles while preserving table structure', () => {
    const result = sanitizeRichHtml(
      '<p style="background:url(javascript:alert(1))" onclick="alert(1)"><a href="javascript:alert(1)">Link</a></p>' +
        '<table><thead><tr><th onclick="alert(1)">Coluna</th></tr></thead><tbody><tr><td style="color:red">Valor</td></tr></tbody></table>',
    );

    expect(result).toBe(
      '<p>Link</p><table><thead><tr><th>Coluna</th></tr></thead><tbody><tr><td>Valor</td></tr></tbody></table>',
    );
  });
});
