namespace BeTre.Leads.Domain.Shared.Lifecycle;

public enum LifecycleOperation
{

    Archive,

    Deactivate,

    SoftDelete,

    HardDelete
}

public sealed record LifecycleRule(
    string Aggregate,
    IReadOnlySet<LifecycleOperation> Allowed,
    string Recovery,
    string Rationale);

public static class LifecyclePolicy
{
    private static LifecycleRule Rule(
        string aggregate,
        string recovery,
        string rationale,
        params LifecycleOperation[] allowed) =>
        new(aggregate, allowed.ToHashSet(), recovery, rationale);

    public static IReadOnlyList<LifecycleRule> All { get; } =
    [
        Rule("Lead", "Reverter IsDeleted em manutencao assistida.",
            "Lead carrega consentimento, origem de captura e a conversao que virou empresa. "
            + "Apagar a linha deixa a empresa sem de onde ela veio.",
            LifecycleOperation.SoftDelete),

        Rule("Company", "Desarquivar pela propria tela; soft delete reverte em manutencao assistida.",
            "Arquivar e a operacao do dia: a conta sai da lista sem sumir do historico. "
            + "Soft delete existe so para o lado perdedor de um merge.",
            LifecycleOperation.Archive, LifecycleOperation.SoftDelete),

        Rule("Contact", "Reverter IsDeleted em manutencao assistida.",
            "Contato aparece em proposta enviada e em atividade concluida. Some da lista, fica na tabela.",
            LifecycleOperation.SoftDelete),

        Rule("Opportunity", "Reverter IsDeleted em manutencao assistida.",
            "Oportunidade e a unidade de forecast: apagar a linha reescreve o passado do funil.",
            LifecycleOperation.SoftDelete),

        Rule("Activity", "Reverter IsDeleted em manutencao assistida.",
            "Atividade concluida e registro de contato com o cliente.",
            LifecycleOperation.SoftDelete),

        Rule("Estimate", "Reverter IsDeleted em manutencao assistida.",
            "Estimativa explica o preco de uma proposta. Sem ela, o numero enviado fica sem origem.",
            LifecycleOperation.SoftDelete),

        Rule("CommercialAgreement", "Nao se aplica: nada sai, nada muda.",
            "Congelado no aceite. Alterar um termo aqui reescreveria o passado sem deixar "
            + "rastro, e e justamente contra isso que o registro existe."),

        Rule("Proposal", "Restaurar pela propria tela; o hard delete do rascunho orfao nao volta.",
            "Proposta enviada e documento que saiu da empresa: sai das listas, fica na tabela. "
            + "Hard delete existe so para o rascunho que nunca participou de nada — nunca "
            + "enviado, sem documento arquivado e sem versao posterior nascida dele. "
            + "ProposalHardDeletePolicy responde com a lista de motivos quando recusa.",
            LifecycleOperation.SoftDelete, LifecycleOperation.HardDelete),

        Rule("Note", "Reverter IsDeleted em manutencao assistida.",
            "Nota interna e contexto comercial para quem pegar a conta depois.",
            LifecycleOperation.SoftDelete),

        Rule("User", "Reativar pela propria tela.",
            "Desativar preserva autoria, ownership e auditoria. O hard delete existe para cadastro "
            + "criado por engano, e so passa quando nenhum registro do CRM aponta para o usuario.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("ServiceCatalogItem", "Reativar pela propria tela.",
            "Item usado em proposta antiga precisa continuar existindo para o documento fazer sentido. "
            + "O hard delete existe para o cadastro criado por engano, e so passa quando nenhuma "
            + "proposta aponta para ele.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("LaborRole", "Reativar pela propria tela.",
            "Papel referenciado por linha de estimativa e por faixa de preco/hora. Inativar tira "
            + "das novas, mantem as antigas. O hard delete existe para o cadastro criado por "
            + "engano, e so passa quando nenhuma estimativa nem tabela de preco aponta para ele.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("PricingTemplate", "Reativar pela propria tela.",
            "Template aplicado a uma estimativa explica como o preco foi montado.",
            LifecycleOperation.Deactivate),

        Rule("OpportunityStage", "Reativar pela propria tela; a etapa excluida nunca moveu nada.",
            "Etapa aparece no historico de movimentacao do funil. O hard delete existe para etapa "
            + "criada por engano, e so passa quando nenhuma oportunidade e nenhum historico a citam.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("OpportunityCategory", "Reativar pela propria tela; a categoria excluida nunca classificou nada.",
            "Categoria classifica oportunidades ja fechadas. O hard delete existe para categoria "
            + "criada por engano, e so passa quando nenhuma oportunidade a cita.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("CommercialSource", "Reativar pela propria tela; a origem excluida nunca explicou um lead.",
            "Origem responde de onde veio o negocio. Apagar uma origem usada deixa o funil do ano "
            + "passado sem procedencia, e para essa o caminho e inativar. O hard delete existe "
            + "para origem criada por engano, e so passa quando nenhum lead a cita e ela nao e o "
            + "fallback que as migrations de classificacao resolvem por id.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("OpportunityLossReason", "Reativar pela propria tela; o motivo excluido nunca explicou uma perda.",
            "Motivo de perda explica o funil fechado. Apagar um motivo usado deixa perdas antigas "
            + "sem causa, que e a informacao que o relatorio procura. O hard delete existe para "
            + "motivo criado por engano, e so passa quando nenhuma oportunidade o cita e ele nao "
            + "e o fallback do catalogo.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("LeadDisqualificationReason", "Reativar pela propria tela; o motivo excluido nunca desqualificou um lead.",
            "Motivo de desqualificacao mede o que chega e nao presta, e apagar um motivo usado "
            + "apaga a medida. O hard delete existe para motivo criado por engano, e so passa "
            + "quando nenhum lead o cita e ele nao e o fallback do catalogo.",
            LifecycleOperation.Deactivate, LifecycleOperation.HardDelete),

        Rule("RateCardRate", "Recriar a faixa; a excluida nunca chegou a valer.",
            "Preco/hora e historico: ele explica quanto custava a hora quando a estimativa foi "
            + "montada. So sai da tabela a faixa que ainda nao entrou em vigor — tipicamente um "
            + "reajuste agendado com data errada.",
            LifecycleOperation.HardDelete),

        Rule("ImportantDate", "Reativar pela tela.",
            "Data que deixou de valer sai das telas e continua na lista. Apagar apagaria "
            + "tambem o registro de que alguem um dia informou aquilo, e a proxima pessoa "
            + "perguntaria de novo. Para apagar de verdade existe a anonimizacao LGPD, que e "
            + "outro pedido e outra trilha.",
            LifecycleOperation.Deactivate),

        Rule("CommunicationPreference", "Nao se aplica: o estado nunca sai.",
            "O 'nao me mande' precisa valer para sempre. Uma operacao que remova a preferencia "
            + "seria uma operacao para voltar a mandar."),

        Rule("CommunicationPreferenceChange", "Nao se aplica: evidencia.",
            "Um historico que pode ser corrigido nao prova nada, e a pergunta que aparece "
            + "depois e exatamente quando a pessoa pediu para sair."),

        Rule("CommunicationTemplate", "Reativar pela tela.",
            "Automacao nova nao encontra template inativo, e envio antigo continua apontando "
            + "para a revisao que usou. A pergunta sobre o passado nao muda de resposta porque "
            + "alguem parou de mandar.",
            LifecycleOperation.Deactivate),

        Rule("CommunicationTemplateRevision", "Nao se aplica: evidencia.",
            "Um envio guarda o numero da revisao que usou. Se a revisao pudesse ser editada, "
            + "'o que foi enviado em maio' mudaria toda vez que alguem corrigisse uma virgula."),

        Rule("AutomationRule", "Religar pela tela.",
            "A regra desligada para de produzir envio e continua explicando os envios que ja "
            + "produziu. O historico aponta para ela por id.",
            LifecycleOperation.Deactivate),

        Rule("CommunicationDelivery", "Nao se aplica: e o registro do envio.",
            "Apagar a linha apagaria a prova do que foi enviado e do que foi pulado por "
            + "opt-out. E tambem devolveria a chave de idempotencia: a mesma ocorrencia sairia "
            + "de novo na proxima execucao do job."),

        Rule("AttachmentMetadata", "Nao se aplica: nada remove.",
            "Anexo carrega PDF de proposta e documento assinado. Um delete aqui apaga o "
            + "documento que a empresa mandou para o cliente."),
    ];

    public static LifecycleRule For(string aggregate) =>
        All.SingleOrDefault(rule => rule.Aggregate == aggregate)
        ?? throw new InvalidOperationException(
            $"Aggregate '{aggregate}' nao esta na matriz de lifecycle. "
            + "Entidade nova decide como sai de circulacao antes de ganhar tela.");

    public static bool Allows(string aggregate, LifecycleOperation operation) =>
        For(aggregate).Allowed.Contains(operation);
}
