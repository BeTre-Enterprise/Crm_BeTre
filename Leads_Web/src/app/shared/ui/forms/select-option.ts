/**
 * Vocabulário de uma opção selecionável.
 *
 * Mora fora de `select-field` porque `Listbox` também o consome, e o campo é quem depende
 * do listbox — não o contrário. `select-field` reexporta o tipo para que os imports
 * existentes continuem válidos.
 */
export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
  /** Segunda linha da opção: e-mail do responsável, código do item, o que desempata. */
  description?: string;
}
