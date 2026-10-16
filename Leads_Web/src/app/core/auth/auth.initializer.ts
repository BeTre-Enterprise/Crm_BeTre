import { inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { AuthService } from './auth.service';

export function initializeAuthSession(): Promise<unknown> {
  return firstValueFrom(inject(AuthService).restoreSession());
}
