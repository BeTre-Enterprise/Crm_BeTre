import { inject, Pipe, PipeTransform } from '@angular/core';

import { UserPreferencesService } from '@core/preferences/user-preferences.service';

/**
 * Data em forma relativa, no fuso do usuário.
 *
 * A fila de leads e a lista de propostas mostram "há quanto tempo isto está aqui", não a data
 * civil: numa fila de trabalho, "3 dias" responde a pergunta e "27/08/26" obriga a calcular. As
 * duas telas implementavam isso cada uma no seu componente, e uma terceira (Empresas) tinha um
 * método de mesmo nome que fazia outra coisa — data absoluta.
 *
 * O motivo de existir como pipe, e não como método de página, é o fuso: os métodos usavam
 * `toLocaleDateString` sem `timeZone`, ou seja, o fuso do NAVEGADOR. Quem opera de outro fuso
 * via a data virar no horário errado, enquanto os pipes compartilhados (`dateValue`,
 * `dateTime`) sempre respeitaram a preferência do usuário. Isto não era inconsistência de
 * estilo, era data errada.
 *
 * Acima de uma semana a forma relativa deixa de ajudar ("38 dias" não situa ninguém) e o pipe
 * volta para a data curta.
 */
@Pipe({
  name: 'relativeDate',
  pure: false,
})
export class RelativeDatePipe implements PipeTransform {
  private readonly preferences = getPreferences();

  transform(value: string | Date | null | undefined): string {
    if (!value) return '-';

    const date = value instanceof Date ? value : new Date(value);
    if (Number.isNaN(date.getTime())) return '-';

    const timeZone = this.preferences?.preferences().timeZone ?? 'America/Sao_Paulo';
    const days = civilDaysBetween(date, new Date(), timeZone);

    if (days === 0) {
      const time = new Intl.DateTimeFormat('pt-BR', { timeStyle: 'short', timeZone }).format(date);
      return `Hoje ${time}`;
    }
    if (days === 1) return 'Ontem';
    if (days > 1 && days <= 6) return `${days} dias`;

    return new Intl.DateTimeFormat('pt-BR', {
      day: '2-digit',
      month: '2-digit',
      year: '2-digit',
      timeZone,
    }).format(date);
  }
}

/**
 * Diferença em DIAS CIVIS no fuso informado — não em blocos de 24h.
 *
 * Uma venda das 23h de ontem e outra da 1h de hoje distam duas horas, mas são "ontem" e "hoje"
 * para quem opera. Subtrair milissegundos responderia "0 dias" para as duas.
 */
function civilDaysBetween(value: Date, now: Date, timeZone: string): number {
  const civil = (date: Date): number => {
    const parts = new Intl.DateTimeFormat('en-CA', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      timeZone,
    }).format(date);
    return Date.parse(`${parts}T00:00:00Z`);
  };

  return Math.round((civil(now) - civil(value)) / 86_400_000);
}

function getPreferences(): UserPreferencesService | null {
  try {
    return inject(UserPreferencesService, { optional: true });
  } catch {
    return null;
  }
}
