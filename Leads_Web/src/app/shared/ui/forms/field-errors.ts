import type { ValidationErrors } from '@angular/forms';

/**
 * Traduz o erro de validação de um controle para uma mensagem única.
 *
 * A ordem importa: o erro vindo da API (`api`) vence os validadores locais, porque ele
 * descreve a razão real pela qual a operação foi recusada — o front pode ter aceitado a
 * entrada e o servidor não.
 *
 * Mensagem escrita para quem está preenchendo o formulário: diz o que fazer, não qual
 * validador falhou.
 */
export function resolveFieldError(
  errors: ValidationErrors | null | undefined,
  label: string,
): string | null {
  if (!errors) return null;

  if (typeof errors['api'] === 'string') return errors['api'];

  if (errors['required']) return `Informe ${lowerFirst(label)}.`;
  if (errors['email']) return 'Informe um e-mail válido.';

  // Validadores brasileiros de `shared/utils/br-input-utils`.
  if (errors['cnpj']) return 'Informe um CNPJ válido.';
  if (errors['cpfCnpj']) return 'Informe um CPF ou CNPJ válido.';
  if (errors['phone']) return 'Informe um telefone válido com DDD.';

  const minLength = errors['minlength'] as { requiredLength: number } | undefined;
  if (minLength) return `Use pelo menos ${minLength.requiredLength} caracteres.`;

  const maxLength = errors['maxlength'] as { requiredLength: number } | undefined;
  if (maxLength) return `Use no máximo ${maxLength.requiredLength} caracteres.`;

  const min = errors['min'] as { min: number } | undefined;
  if (min) return `O valor mínimo é ${min.min}.`;

  const max = errors['max'] as { max: number } | undefined;
  if (max) return `O valor máximo é ${max.max}.`;

  if (errors['pattern']) return `${label} está em um formato inválido.`;

  // Validador próprio que já traz a mensagem pronta.
  const first = Object.values(errors).find((value) => typeof value === 'string');
  if (typeof first === 'string') return first;

  return `Revise ${lowerFirst(label)}.`;
}

function lowerFirst(value: string): string {
  return value.charAt(0).toLowerCase() + value.slice(1);
}
