/* eslint-disable */

/**
 * Motivo classificado, e nao texto livre: "opt-out", "Opt Out" e "cliente pediu para
 * sair" seriam tres respostas para a mesma coisa, e nenhuma chegaria a um relatorio.
 * Nenhum destes valores carrega PII.
 */
export type DeliverySkipReason = 'None' | 'NotAllowed' | 'NoAddress' | 'TemplateInactive' | 'RenderFailed' | 'RuleInactive';

