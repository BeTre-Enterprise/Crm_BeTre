# Matriz de fim de vida por aggregate

Como cada registro sai de circulacao, e o que acontece depois.

O CRM combinava `IsDeleted`, `IsArchived` e `IsActive` de formas diferentes por modulo,
sem nada dizendo qual era a certa. O risco nunca foi a inconsistencia em si: e a acao
destrutiva que entra por engano no lugar errado e leva historico junto.

A matriz vive em `src/BeTre.Leads.Domain/Shared/Lifecycle/LifecyclePolicy.cs`, e
`LifecycleMatrixTests` compara **este documento** com aquele codigo, com o dominio e com
todo lugar que remove linha. Paragrafo nao reprova pull request.

## As quatro operacoes

| Operacao | O que faz | Quando |
| --- | --- | --- |
| **Archive** | Sai da operacao do dia, continua consultavel, volta sem perda | Conta que parou de comprar |
| **Deactivate** | Para de ser oferecido em novos registros; o que ja referencia continua valendo | Item de catalogo descontinuado |
| **SoftDelete** | Some das telas, permanece na tabela para auditoria, LGPD e migracao | Registro criado por engano, lado perdedor de um merge |
| **HardDelete** | Sai da tabela | So o que nunca participou de nada |

## A matriz

| Aggregate | Operacoes | Recuperacao | Por que |
| --- | --- | --- | --- |
| `Lead` | SoftDelete | Reverter `IsDeleted` em manutencao assistida | Carrega consentimento, origem de captura e a conversao que virou empresa |
| `Company` | Archive, SoftDelete | Desarquivar pela tela; soft delete em manutencao assistida | Arquivar e a operacao do dia; soft delete existe para o lado perdedor de um merge |
| `Contact` | SoftDelete | Reverter `IsDeleted` em manutencao assistida | Aparece em proposta enviada e atividade concluida |
| `Opportunity` | SoftDelete | Reverter `IsDeleted` em manutencao assistida | E a unidade de forecast: apagar reescreve o passado do funil |
| `Activity` | SoftDelete (apagar) ou `Cancel` (nao vai acontecer) | Reverter `IsDeleted` em manutencao assistida; cancelamento nao se desfaz | Atividade concluida e registro de contato com o cliente. Cancelar e apagar sao decisoes diferentes: a cancelada continua consultavel e na timeline, com motivo; a apagada sai das listas |
| `Estimate` | SoftDelete | Reverter `IsDeleted` em manutencao assistida | Explica o preco de uma proposta |
| `Proposal` | SoftDelete, HardDelete | Restaurar pela propria tela; o hard delete do rascunho orfao nao volta | Documento que saiu da empresa: sai das listas, fica na tabela, e o PDF arquivado continua apontando para ela. Hard delete so para o rascunho que nunca participou de nada — nunca enviado, sem documento arquivado e sem versao posterior nascida dele; exige motivo, registrado na auditoria, e a recusa vem com a lista de impedimentos. `Cancelled` e outra coisa: e status, nao fim de vida — a empresa retirou a proposta, e a linha continua nas listas |
| `Note` | SoftDelete | Reverter `IsDeleted` em manutencao assistida | Contexto comercial para quem pegar a conta depois |
| `User` | Deactivate, HardDelete | Reativar pela tela | Desativar preserva autoria e auditoria; hard delete so sem nenhum vinculo |
| `ServiceCatalogItem` | Deactivate, HardDelete | Reativar pela tela | Usado em proposta antiga; hard delete so para item que nunca apareceu em nenhuma proposta, inclusive as com soft delete. Exige motivo, registrado na auditoria |
| `LaborRole` | Deactivate, HardDelete | Reativar pela tela | Referenciado por linha de estimativa e por faixa de preco/hora; hard delete so para papel que nunca foi vendido nem precificado, inclusive em estimativa com soft delete. Exige motivo, registrado na auditoria |
| `PricingTemplate` | Deactivate | Reativar pela tela | Explica como o preco foi montado |
| `OpportunityStage` | Deactivate, HardDelete | Reativar pela tela | Aparece no historico de movimentacao; hard delete so para etapa que nunca recebeu nem viu passar oportunidade, nem foi citada em evento de timeline. Exige motivo, registrado na auditoria |
| `OpportunityCategory` | Deactivate, HardDelete | Reativar pela tela | Classifica oportunidades ja fechadas; hard delete so para categoria que nunca classificou nada |
| `CommercialSource` | Deactivate, HardDelete | Reativar pela tela | Responde de onde veio o negocio no funil do ano passado; hard delete so para origem sem lead e que nao e o fallback |
| `OpportunityLossReason` | Deactivate, HardDelete | Reativar pela tela | Explica o funil fechado; hard delete so para motivo sem perda e que nao e o fallback |
| `LeadDisqualificationReason` | Deactivate, HardDelete | Reativar pela tela | Mede o que chega e nao presta; hard delete so para motivo sem lead e que nao e o fallback |
| `RateCardRate` | HardDelete | Recriar a faixa | Ver abaixo |
| `CommercialAgreement` | — | Nao se aplica: nada sai, nada muda | Congelado no aceite. Nao ha arquivar, soft delete, apagar nem `Update` no dominio: alterar um termo reescreveria o passado sem deixar rastro. Renegociacao e versao nova de proposta, e acordo novo sai dela |
| `ImportantDate` | Deactivate | Reativar pela tela | Data que deixou de valer fica inativa e continua na lista: apagar apagaria tambem o registro de que alguem um dia informou aquilo, e a proxima pessoa perguntaria de novo. Para apagar de verdade existe a anonimizacao LGPD, que e outro pedido e outra trilha |
| `CommunicationPreference` | — | Nao se aplica | O estado nunca e apagado, nem pela anonimizacao: apagar um opt-out devolveria a pessoa para a lista de disparo no dia seguinte. A anonimizacao apaga so a **evidencia** |
| `CommunicationPreferenceChange` | — | Nao se aplica: evidencia | Historico imutavel. A entidade nao tem um so metodo de escrita depois do construtor, e a FK e `Restrict` — apagar o contato nao pode apagar a prova de que ele pediu para parar de receber |
| `CommunicationTemplate` | Deactivate | Reativar pela tela | Automacao nova nao encontra template inativo, e envio antigo continua apontando para a revisao que usou. Apagar levaria junto as revisoes, e com elas a resposta para "o que a gente mandou no ano passado" |
| `CommunicationTemplateRevision` | — | Nao se aplica: evidencia | Conteudo congelado, sem metodo de escrita depois do construtor. Editar o template cria revisao nova; se a revisao pudesse ser editada, "o que foi enviado em maio" mudaria a cada correcao de virgula |
| `AutomationRule` | Deactivate | Religar pela tela | A regra desligada para de produzir envio e continua explicando os envios que ja produziu; o historico aponta para ela por id |
| `CommunicationDelivery` | — | Nao se aplica: e o registro do envio | Apagar a linha apagaria a prova do que foi enviado e do que foi pulado por opt-out, e devolveria a chave de idempotencia — a mesma ocorrencia sairia de novo na proxima execucao |
| `AttachmentMetadata` | — | Nao se aplica | Nada remove |

## Os hard deletes

Cada um tem um bloqueio antes, e nenhum passa sobre registro que participou de alguma coisa.

**`User`** — existe para cadastro criado por engano. `UserManagementService` recusa quando o
alvo e o proprio usuario, quando tem papel Admin, ou quando qualquer registro do CRM aponta
para ele; a mensagem lista o que prende. Apagar quem assinou uma proposta nao apaga o
passado: deixa o passado sem autor.

**`RateCardRate`** — a faixa de preco/hora e historico: ela explica quanto custava a hora
quando uma estimativa foi montada, e a linha da estimativa guarda so o valor, nao o porque.
`RateCardService` recusa apagar faixa com `ValidFrom` no passado. O que sai da tabela e o
reajuste agendado com data errada, corrigido antes de valer. Depois disso, o caminho e
encerrar a vigencia com `ValidTo`.

**Catalogos de referencia** — o contrato completo esta em
[`reference-catalogs.md`](reference-catalogs.md) — (`OpportunityStage`, `OpportunityCategory`, `CommercialSource`,
`OpportunityLossReason`, `LeadDisqualificationReason`) — mesmo criterio do `User`: existe
para cadastro criado por engano, e nada mais. `ReferenceCatalogGuard` recusa em tres
etapas, nesta ordem — a matriz, depois o fallback do catalogo, depois o uso — e o conflito
nomeia a dependencia e a contagem em vez de mandar o usuario procurar.

A contagem de uso ignora o query filter de soft delete de proposito: um lead ou uma
oportunidade com `IsDeleted` continua apontando para a referencia no banco. Contar so o que
aparece na tela liberaria a exclusao e a FK recusaria a operacao depois, com erro de banco
em vez de conflito explicado.

O registro de fallback (`outro`) nunca sai: as migrations de classificacao o resolvem por
id deterministico para nao perder o texto original, e apagar a linha faz o upgrade falhar
na proxima copia do banco que ainda nao passou por ele.

A operacao do dia a dia continua sendo **inativar**. Referencia que ja explicou um lead, uma
perda ou uma oportunidade nao sai da tabela nunca — inativa-la para de oferece-la em
registro novo sem mexer no historico.

## `AttachmentMetadata` nao tem operacao

E a linha mais importante da tabela, e por isso esta escrita. Anexo carrega PDF de proposta
e documento assinado; um delete aqui apaga o que a empresa mandou para o cliente. A ausencia
precisa constar — senao o proximo "faltou um delete aqui" parece lacuna, e nao decisao.

## Query filters e o que eles nao podem esconder

Todo aggregate com soft delete tem `HasQueryFilter(x => !x.IsDeleted)`. Sem o filtro global,
cada consulta nova precisaria lembrar de `!IsDeleted` — e uma delas nao lembraria,
devolvendo registro apagado numa lista qualquer.

Dois caminhos furam o filtro de proposito, e ambos estao certos:

- **LGPD** (`LgpdRepository`) usa `IgnoreQueryFilters()`. Um lead soft-deletado ainda tem
  dado pessoal na tabela: se a exportacao ou a anonimizacao nao o alcancassem, o titular
  receberia uma resposta incompleta e o dado sobreviveria ao pedido de exclusao — invisivel,
  o que e pior do que visivel.
- **Purga de dados sensiveis de lead** (`LeadSensitiveDataPurger`), pelo mesmo motivo.

Auditoria (`AuditLog`) nao tem filtro nenhum: ela registra o que aconteceu, inclusive com
registros que depois sumiram das telas.

## Repositorio com metodo `Delete` que faz soft delete

`ContactRepository.Delete` e `LeadRepository.Delete` chamam `SoftDelete()`. O nome vem da
epoca em que as duas coisas eram a mesma; hoje sao diferentes, e quem ler so o nome pode
concluir que a linha sai da tabela. `LifecycleMatrixTests` cobre a consequencia — nenhuma
chamada de `Remove` aparece nesses modulos — mas o nome ainda induz ao erro.

## Entidade nova

Decide como sai de circulacao **antes** de ganhar tela. Sem entrada em `LifecyclePolicy`,
`LifecyclePolicy.For` lanca, e os testes da matriz reprovam.
