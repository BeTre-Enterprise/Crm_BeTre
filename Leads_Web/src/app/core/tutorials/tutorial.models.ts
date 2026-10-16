import type { AuthRole } from '@core/auth/auth.models';

export type TutorialPlacement = 'auto' | 'top' | 'bottom' | 'left' | 'right' | 'center';

export interface TutorialStep {
  id: string;
  title: string;
  description: string;
  selector?: string;
  placement?: TutorialPlacement;
  eyebrow?: string;
}

export interface TutorialDefinition {
  id: string;
  title: string;
  summary: string;
  /**
   * O grupo da Central de Ajuda.
   *
   * São os mesmos rótulos do menu, mais `Geral` e `Conta` para o que não é um destino do
   * menu. Quando os dois discordam, a pessoa procura o tutorial da tela onde ela acha que a
   * tela está — e a Central diz que ele não existe. Um teste compara as duas listas.
   */
  category:
    | 'Geral'
    | 'Meu dia'
    | 'Clientes e negócios'
    | 'Catálogo e configuração'
    | 'Administração'
    | 'Conta';
  route?: string;
  routePrefixes?: readonly string[];
  roles?: readonly AuthRole[];
  steps: readonly TutorialStep[];
}

export interface TutorialProgress {
  completedOnboardingVersion?: string;
  lastSeenTutorialVersion?: string;
  completedTours?: Record<string, string>;
  progress?: Record<string, number>;
}
