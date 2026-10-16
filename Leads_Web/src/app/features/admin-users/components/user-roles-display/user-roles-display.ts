import { Component, Input } from '@angular/core';

import { roleLabel } from '../../models/admin-users.models';

@Component({
  selector: 'app-user-roles-display',
  templateUrl: './user-roles-display.html',
  styleUrl: './user-roles-display.scss',
})
export class UserRolesDisplay {
  @Input() roles: readonly string[] = [];

  protected readonly label = roleLabel;
}
