import { inject, Pipe, PipeTransform } from '@angular/core';

import { UserPreferencesService } from '@core/preferences/user-preferences.service';

@Pipe({
  name: 'dateTime',
  pure: false,
})
export class DateTimePipe implements PipeTransform {
  private readonly preferences = getPreferences();

  transform(value: string | Date | null | undefined): string {
    if (!value) {
      return '-';
    }

    const date = value instanceof Date ? value : new Date(value);

    if (Number.isNaN(date.getTime())) {
      return '-';
    }

    return new Intl.DateTimeFormat('pt-BR', {
      dateStyle: 'short',
      timeStyle: 'short',
      timeZone: this.preferences?.preferences().timeZone ?? 'America/Sao_Paulo',
    }).format(date);
  }
}

function getPreferences(): UserPreferencesService | null {
  try {
    return inject(UserPreferencesService, { optional: true });
  } catch {
    return null;
  }
}
