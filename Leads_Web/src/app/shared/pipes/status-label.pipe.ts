import { Pipe, PipeTransform } from '@angular/core';

const knownLabels: Record<string, string> = {
  open: 'Aberto',
  done: 'Concluído',
  won: 'Ganho',
  lost: 'Perdido',
  sent: 'Enviado',
  accepted: 'Aceito',
  rejected: 'Rejeitado',
  active: 'Ativo',
  inactive: 'Inativo',
  draft: 'Rascunho',
};

@Pipe({
  name: 'statusLabel',
})
export class StatusLabelPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    if (!value) {
      return '-';
    }

    const key = value.trim().toLowerCase();
    return knownLabels[key] ?? value;
  }
}
