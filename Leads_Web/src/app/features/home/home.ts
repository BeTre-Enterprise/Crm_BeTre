import { Component } from '@angular/core';

interface WorkspaceItem {
  readonly label: string;
  readonly detail: string;
}

@Component({
  selector: 'app-home',
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  protected readonly workspaceItems: readonly WorkspaceItem[] = [
    {
      label: 'Pipeline',
      detail: 'Board e oportunidades serão carregados neste workspace.',
    },
    {
      label: 'Agenda',
      detail: 'Follow-ups e atividades ficam acessíveis pela navegação principal.',
    },
    {
      label: 'Pricing',
      detail: 'Estimativas, propostas e templates comerciais já têm rotas preparadas.',
    },
    {
      label: 'Administração',
      detail: 'Menus administrativos aparecem apenas para usuários com role Admin.',
    },
  ];
}
