import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

export type ActivityMutation = 'created' | 'updated' | 'completed' | 'deleted';

@Injectable({ providedIn: 'root' })
export class ActivityRefreshService {
  private readonly mutations = new Subject<ActivityMutation>();

  readonly changed$ = this.mutations.asObservable();

  notify(mutation: ActivityMutation): void {
    this.mutations.next(mutation);
  }
}
