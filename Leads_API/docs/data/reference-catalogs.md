# Catálogos de referência comercial — contrato único

Documento normativo da Issue `Leads_API#32`. O CRM tem cinco catálogos configuráveis com a
mesma forma, que nasceram em momentos diferentes:

| Catálogo | Rota | Agregado | Quem aponta para ele |
| --- | --- | --- | --- |
| Origem comercial | `/api/v1/commercial-sources` | `CommercialSource` | `Lead.SourceId` |
| Motivo de perda | `/api/v1/opportunity-loss-reasons` | `OpportunityLossReason` | `Opportunity.LossReasonId` |
| Motivo de desqualificação | `/api/v1/lead-disqualification-reasons` | `LeadDisqualificationReason` | `Lead.DisqualificationReasonId` |
| Categoria de oportunidade | `/api/v1/opportunity-categories` | `OpportunityCategory` | `Opportunity.CategoryId` |
| Etapa do funil | `/api/v1/opportunity-stages` | `OpportunityStage` | `Opportunity.StageId`, `OpportunityStageHistory` |

**O que se unifica é a política, não o armazenamento.** Cada catálogo continua com domínio
próprio, tabela própria e FK tipada ([ADR-0002](../architecture/adr-0002-fronteiras-de-modulo.md)).
Não existe tabela EAV nem `ReferenceValue` genérica: perda e desqualificação são catálogos
separados de propósito — "sem orçamento" para um lead que nunca chegou a orçamento não é a
mesma resposta comercial que para um negócio que recebeu proposta.

---

## 1. O contrato

Os cinco expõem exatamente o mesmo conjunto de operações:

| Operação | Método e rota | Capability |
| --- | --- | --- |
| Listar | `GET /` (`?activeOnly=true`) | `pipeline-config.read` |
| Detalhar | `GET /{id}` | `pipeline-config.read` |
| Criar | `POST /` | `pipeline-config.write` |
| Alterar | `PUT /{id}` | `pipeline-config.write` |
| Inativar | `POST /{id}/deactivate` | `pipeline-config.write` |
| Reativar | `POST /{id}/activate` | `pipeline-config.write` |
| Excluir | `DELETE /{id}` | `pipeline-config.delete` |

A etapa do funil tem `POST /reorder` a mais, porque a ordem dela é semântica — ela desenha o
funil — e não apresentação.

Campo `code` existe onde a classificação precisa sobreviver a uma renomeação: origem e
motivos. Categoria e etapa são identificadas por nome, e por isso o nome delas passou a ser
único como já era o das outras.

`ReferenceCatalogContractTests.Todo_catalogo_de_referencia_expoe_o_mesmo_contrato` compara os
cinco controllers por reflexão — método, rota, capability e códigos de resposta declarados —
e falha quando um diverge. É o que impede o sexto catálogo de nascer com contrato próprio.

---

## 2. Inativar é a operação do dia a dia

Inativar para de oferecer o registro em lançamento novo e **não toca o histórico**. É sempre
permitido, mesmo com o catálogo em uso — na verdade, é justamente aí que ele serve.

Reativar existe pela mesma razão: inativar por engano acontece (nome parecido, lista longa),
e sem esse caminho desfazer viraria `UPDATE` no banco de produção.

---

## 3. Excluir é a operação rara

`DELETE` existe para o cadastro criado por engano, e nada além disso. É o mesmo critério do
hard delete de usuário, já na [matriz de lifecycle](lifecycle-matrix.md).

`ReferenceCatalogGuard` recusa em três etapas, **nesta ordem**:

| # | Guarda | Conflito | Por que nesta posição |
| --- | --- | --- | --- |
| 1 | A matriz de lifecycle permite hard delete? | `lifecycle_forbidden` | É decisão de produto: não adianta liberar dados se a resposta é não |
| 2 | É o registro de fallback do catálogo? | `reference_is_fallback` | Dependência de migration, não de dados |
| 3 | Alguém aponta para ele? | `reference_in_use` | Dependência de dados, a mais fácil de o usuário resolver |

A ordem importa: sem ela o usuário liberaria dez leads para descobrir no fim que aquele
registro nunca poderia sair.

O conflito **nomeia a dependência e a contagem** — `3 em leads`, `1 em histórico de
movimentação`. "Não foi possível excluir" manda o usuário adivinhar onde procurar.

### A contagem ignora o soft delete

`CountUsagesAsync` usa `IgnoreQueryFilters()`. Um lead ou uma oportunidade com `IsDeleted`
continua apontando para a referência **no banco**. Contar só o que aparece na tela liberaria
a exclusão, e a FK recusaria a operação logo depois — devolvendo erro de banco em vez do
conflito explicado.

### O fallback nunca sai

O registro `outro` de cada catálogo é resolvido **por id determinístico** pelas migrations de
classificação (`CRM035`, `CRM036`), para não perder o texto original de um valor legado que
não casa com nada conhecido. Apagar a linha faz o upgrade falhar na próxima cópia do banco
que ainda não passou por ele — inclusive a cópia que alguém restaura para investigar um
incidente.

### O motivo é obrigatório

A exclusão exige `reason` — texto livre, guardado no `MetadataJson` da auditoria. É a mesma
razão de ser do registro de auditoria levada até o fim: a linha some, e seis meses depois
"quem apagou" não responde nada sem "por que" ao lado, porque o próprio registro não existe
mais para explicar.

O motivo é cobrado **depois** da checagem de uso, e não antes: pedir a justificativa para só
então responder "está em uso" faria a pessoa escrever para nada. A regra mora no
`ReferenceCatalogGuard` e vale para os cinco catálogos — mantê-la em um só recriaria a
divergência de contrato que o guard existe para acabar.

### A capability é separada

`pipeline-config.delete` não acompanha `pipeline-config.write`, pelo mesmo motivo de
`users.delete` e `catalog.delete`: quem configura o funil no dia a dia não precisa do poder
de tirar linha da tabela. Ela é concedida só ao Admin e está na lista de capabilities
destrutivas, de onde a matriz de permissão a lê.

A proteção real, ainda assim, é a checagem de uso — a capability apenas mantém a operação
rara nas mãos de quem responde por ela.

---

## 4. Auditoria

Toda mutação dos cinco catálogos é auditada: criar, alterar, inativar, reativar, reordenar e
excluir. Na exclusão o audit é escrito com o retrato anterior nos dois lados, porque depois do
commit a linha não existe mais para ser serializada — **o registro do que foi apagado é a
única coisa que sobra**.

O `EntityType` distingue os dois catálogos de motivo: sem isso, "motivo inativado" não diria
qual dos dois, e a auditoria perderia a metade útil da informação.
