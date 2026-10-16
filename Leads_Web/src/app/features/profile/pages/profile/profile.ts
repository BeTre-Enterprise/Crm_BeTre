import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';

type ProfileTab = 'account' | 'security' | 'preferences' | 'privacy';

@Component({
  selector: 'app-profile-page',
  imports: [RouterLink],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class ProfilePage {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly tab = signal<ProfileTab>('account');
  protected readonly initials = computed(() => {
    const label = this.auth.user()?.name || this.auth.user()?.email || '?';
    return label
      .split(' ')
      .slice(0, 2)
      .map((part) => part[0] ?? '')
      .join('')
      .toUpperCase();
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.tab.set(toProfileTab(params.get('tab')));
    });
  }
}

function toProfileTab(value: string | null): ProfileTab {
  if (value === 'security' || value === 'preferences' || value === 'privacy') {
    return value;
  }

  return 'account';
}
