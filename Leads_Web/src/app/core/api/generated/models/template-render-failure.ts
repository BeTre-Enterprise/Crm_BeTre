/* eslint-disable */

/**
 * Por que a renderizacao nao produziu mensagem. `MissingVariable` bloqueia de proposito:
 * trocar a variavel que falta por vazio produziria "Feliz aniversario, !" na caixa de
 * entrada de um cliente, e um envio errado nao pode ser desfeito.
 */
export type TemplateRenderFailure = 'None' | 'MissingVariable' | 'UnknownVariable';

