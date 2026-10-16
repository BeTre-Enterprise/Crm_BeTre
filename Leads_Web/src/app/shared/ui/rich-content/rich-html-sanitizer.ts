const ALLOWED_TAGS = new Set([
  'P',
  'BR',
  'STRONG',
  'B',
  'EM',
  'I',
  'U',
  'UL',
  'OL',
  'LI',
  'TABLE',
  'THEAD',
  'TBODY',
  'TR',
  'TH',
  'TD',
  'H3',
  'H4',
]);

const BLOCKED_TAGS = new Set(['SCRIPT', 'STYLE', 'IFRAME', 'OBJECT', 'EMBED', 'SVG', 'IMG']);

export function sanitizeRichHtml(value: string): string {
  if (!value.trim()) return '';

  const document = new DOMParser().parseFromString(`<body>${value}</body>`, 'text/html');
  const elements = Array.from(document.body.querySelectorAll('*')).reverse();

  for (const element of elements) {
    if (BLOCKED_TAGS.has(element.tagName)) {
      element.remove();
      continue;
    }

    if (!ALLOWED_TAGS.has(element.tagName)) {
      element.replaceWith(...Array.from(element.childNodes));
      continue;
    }

    for (const attribute of Array.from(element.attributes)) {
      element.removeAttribute(attribute.name);
    }
  }

  return document.body.innerHTML;
}
