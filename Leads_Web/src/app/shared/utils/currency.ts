export interface CurrencyOption {
  code: string;
  flag: string;
  label: string;
  locale: string;
}

export const CURRENCY_OPTIONS: readonly CurrencyOption[] = [
  { code: 'BRL', flag: '🇧🇷', label: 'Real brasileiro', locale: 'pt-BR' },
  { code: 'USD', flag: '🇺🇸', label: 'Dólar americano', locale: 'en-US' },
  { code: 'EUR', flag: '🇪🇺', label: 'Euro', locale: 'de-DE' },
  { code: 'GBP', flag: '🇬🇧', label: 'Libra esterlina', locale: 'en-GB' },
  { code: 'CAD', flag: '🇨🇦', label: 'Dólar canadense', locale: 'en-CA' },
  { code: 'ARS', flag: '🇦🇷', label: 'Peso argentino', locale: 'es-AR' },
  { code: 'CLP', flag: '🇨🇱', label: 'Peso chileno', locale: 'es-CL' },
  { code: 'PYG', flag: '🇵🇾', label: 'Guarani paraguaio', locale: 'es-PY' },
];

export function currencyOption(code?: string | null): CurrencyOption {
  const normalized = code?.trim().toUpperCase();
  return CURRENCY_OPTIONS.find((item) => item.code === normalized) ?? CURRENCY_OPTIONS[0];
}

export function currencySymbol(code?: string | null): string {
  const option = currencyOption(code);
  return (
    new Intl.NumberFormat(option.locale, {
      style: 'currency',
      currency: option.code,
      currencyDisplay: 'narrowSymbol',
    })
      .formatToParts(0)
      .find((part) => part.type === 'currency')?.value ?? option.code
  );
}

export function formatCurrencyInput(value: number, code?: string | null): string {
  const option = currencyOption(code);
  return new Intl.NumberFormat(option.locale, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
    useGrouping: true,
  }).format(Number.isFinite(value) ? value : 0);
}

export function parseCurrencyInput(value: string, code?: string | null): number | null {
  const option = currencyOption(code);
  const parts = new Intl.NumberFormat(option.locale).formatToParts(12345.6);
  const group = parts.find((part) => part.type === 'group')?.value ?? ',';
  const decimal = parts.find((part) => part.type === 'decimal')?.value ?? '.';
  const normalized = value
    .replace(new RegExp(`\\${group}`, 'g'), '')
    .replace(decimal, '.')
    .replace(/[^\d.-]/g, '');
  if (!normalized.trim()) return null;
  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : null;
}
