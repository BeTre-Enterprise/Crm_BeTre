# Matriz de permissoes

Fonte da decisao de autorizacao do CRM. O codigo correspondente esta em
`src/BeTre.Leads.Application/Auth/`: `Capabilities`, `OwnershipScope` e
`RoleCapabilityMatrix`. `PermissionMatrixTests` compara este documento com o codigo e com
os controllers — nenhum dos tres pode divergir em silencio.

**O backend e a fonte de verdade.** O Frontend reflete permissoes para nao oferecer uma
acao que vai falhar; esconder botao nunca e controle de acesso.

## Por que capability, e nao so papel

Papel responde "quem e voce". Nao responde "esta operacao apaga dado?", "isso expoe dado
pessoal?", "isso e configuracao do funil?". Com quatro papeis e uma politica por papel,
decisoes diferentes acabam na mesma politica so porque hoje o mesmo grupo as executa — e
mudar uma delas move as outras junto, sem que ninguem peca.

Capability tem o formato **recurso** ponto **acao**, minusculo, com hifen na acao composta (`opportunities.move-stage`). **O nome e contrato**:
aparece em teste, aqui e, quando o Frontend refletir permissoes, no token. Renomear e
mudanca de contrato.

## Papeis

Quatro, de proposito. A granularidade vive nas capabilities.

| Papel | Quem e |
| --- | --- |
| `Admin` | Administrador do CRM. Unico com usuarios e LGPD. |
| `GestorComercial` | Responde pela operacao comercial inteira: redistribui carteira, aprova, desempata, configura o funil. |
| `Comercial` | Opera o funil. Ve tudo, escreve em tudo, mas so apaga o que e seu. |
| `Leitura` | Consulta. Nao muda dado de negocio. |

Um papel "Financeiro-comercial" nao existe: nenhuma operacao atual do CRM deixa de ser
coberta pelos quatro. Criar o papel antes do uso e criar papel sem dono.

## Escopo de ownership

Ter a capability responde "pode fazer isso?"; o escopo responde "sobre quais registros?".
Sem escopo, "pode editar oportunidade" vira "pode editar qualquer oportunidade", e a
diferenca so aparece quando alguem troca o GUID na URL.

| Escopo | Significado |
| --- | --- |
| `mine` | Registros cujo `OwnerUserId` e o usuario; quando o agregado nao tem dono, quem criou. **Registro sem dono e sem criador conhecido nao entra** — ausencia de dono nao concede acesso. |
| `team` | Registros da equipe. **Reservado**: o CRM nao modela equipe, nenhum papel recebe este escopo hoje, e nenhum handler pode trata-lo como sinonimo de `all` — isso viraria ampliacao silenciosa no dia em que equipes existirem. |
| `all` | Todos os registros da organizacao. |

Papeis somam: quem acumula `Comercial` e `GestorComercial` fica com o escopo **mais
amplo** entre os dois.

`ownerUserId` vindo do cliente e **dado de entrada**, nunca prova de acesso: o escopo e
resolvido a partir do registro no banco e do `sub` do token.

## Matriz por papel

`—` = sem a capability.

| Capability | Admin | GestorComercial | Comercial | Leitura |
| --- | --- | --- | --- | --- |
| `leads.read` | all | all | all | all |
| `leads.read-sensitive` | all | — | — | — |
| `leads.write` | all | all | all | — |
| `leads.assign` | all | all | — | — |
| `leads.qualify` | all | all | all | — |
| `leads.merge` | all | all | — | — |
| `leads.delete` | all | all | — | — |
| `companies.read` | all | all | all | all |
| `companies.write` | all | all | all | — |
| `companies.merge` | all | all | — | — |
| `companies.archive` | all | all | all | — |
| `contacts.read` | all | all | all | all |
| `contacts.write` | all | all | all | — |
| `contacts.merge` | all | all | — | — |
| `contacts.delete` | all | all | — | — |
| `opportunities.read` | all | all | all | all |
| `opportunities.write` | all | all | all | — |
| `opportunities.move-stage` | all | all | all | — |
| `opportunities.close` | all | all | all | — |
| `opportunities.delete` | all | all | mine | — |
| `activities.read` | all | all | all | all |
| `activities.write` | all | all | all | — |
| `activities.complete` | all | all | all | — |
| `activities.delete` | all | all | mine | — |
| `estimates.read` | all | all | all | all |
| `estimates.write` | all | all | all | — |
| `estimates.approve` | all | all | all | — |
| `estimates.delete` | all | all | mine | — |
| `proposals.read` | all | all | all | all |
| `proposals.write` | all | all | all | — |
| `proposals.send` | all | all | all | — |
| `proposals.decide` | all | all | all | — |
| `proposals.export` | all | all | all | — |
| `proposals.delete` | all | — | — | — |
| `attachments.read` | all | all | all | all |
| `attachments.write` | all | all | all | — |
| `attachments.download` | all | all | all | all |
| `notes.read` | all | all | all | all |
| `notes.write` | all | all | all | — |
| `timeline.read` | all | all | all | all |
| `timeline.write` | all | all | all | — |
| `notifications.read-own` | all | mine | mine | mine |
| `notifications.manage-own` | all | mine | mine | mine |
| `catalog.read` | all | all | all | all |
| `catalog.write` | all | all | all | — |
| `catalog.delete` | all | all | — | — |
| `pipeline-config.read` | all | all | all | all |
| `pipeline-config.write` | all | all | — | — |
| `pipeline-config.delete` | all | — | — | — |
| `communication-templates.read` | all | all | all | all |
| `communication-templates.write` | all | all | — | — |
| `communication-automations.read` | all | all | all | all |
| `communication-automations.write` | all | all | — | — |
| `crm.read` | all | all | all | all |
| `search.read` | all | all | all | all |
| `audit.read` | all | all | — | — |
| `lgpd.read` | all | — | — | — |
| `lgpd.export` | all | — | — | — |
| `lgpd.anonymize` | all | — | — | — |
| `users.read` | all | — | — | — |
| `users.write` | all | — | — | — |
| `users.reset-password` | all | — | — | — |
| `users.delete` | all | — | — | — |

### `Leitura` nunca muda dado de negocio

`notifications.manage-own` e a **unica** capability de escrita concedida a `Leitura`, e ela
nao muda dado do CRM: marca como lida uma notificacao do proprio usuario. A excecao e
nominal e verificada em teste — qualquer outra capability fora de `Capabilities.ReadOnly`
nesse papel reprova.

### Destrutivo e sensivel tem permissao propria

Apagar e consolidar (`*.delete`, `*.merge`, `lgpd.anonymize`) sao capabilities separadas da
escrita: nao acompanham "pode editar". Merge entra na lista porque o perdedor deixa de
existir como registro proprio.

LGPD, auditoria, usuarios e os campos tecnicos do lead (`Capabilities.Sensitive`) nunca
acompanham papel comercial por tabela: sao concedidos nominalmente.

`leads.read-sensitive` cobre IP de origem, user agent e pagina de captura — dados que nao
pertencem a operacao comercial. Quem trabalha o funil nao precisa deles, e cada leitura fica
no audit como `LeadSensitiveRead`.

## Matriz por endpoint

Capability exigida por endpoint. O escopo aplicado e o do papel, conforme a tabela acima.

### Leads

| Endpoint | Capability |
| --- | --- |
| `POST /api/v1/leads` | _publico_ (captura anonima, com rate limit e captcha) |
| `GET /api/v1/admin/leads` | `leads.read` |
| `GET /api/v1/admin/leads/duplicates` | `leads.read` |
| `GET /api/v1/admin/leads/{id}` | `leads.read`; `includeSensitive=true` exige tambem `leads.read-sensitive` |
| `POST /api/v1/admin/leads` | `leads.write` |
| `PUT /api/v1/admin/leads/{id}` | `leads.write` |
| `POST /api/v1/admin/leads/{id}/mark-processed` | `leads.write` |
| `POST /api/v1/admin/leads/{id}/discard` | `leads.write` |
| `PUT /api/v1/admin/leads/{id}/priority` | `leads.write` |
| `GET /api/v1/admin/leads/{id}/score` | `leads.read` |
| `GET /api/v1/admin/leads/{id}/whatsapp` | `leads.read` (conversa do WhatsApp do lead; mostra só o final do telefone) |
| `POST /api/v1/admin/leads/{id}/whatsapp/messages` | `leads.write`; só dentro da janela de 24 h, sem opt-out e com o WhatsApp ligado (`409` caso contrário) |
| `POST /api/v1/admin/leads/duplicates/preflight` | `leads.read` |
| `GET /api/v1/admin/leads/converted-into` | `leads.read` |
| `GET /api/v1/admin/leads/{id}/conversion-suggestions` | `leads.qualify` |
| `POST /api/v1/admin/leads/rescore` | `leads.write` |
| `POST /api/v1/admin/leads/{id}/assign-owner` | `leads.assign` |
| `POST /api/v1/admin/leads/{id}/qualify` | `leads.qualify` |
| `POST /api/v1/admin/leads/{id}/convert` | `leads.qualify` |
| `POST /api/v1/admin/leads/{winnerId}/merge` | `leads.merge` |
| `POST /api/v1/admin/leads/{winnerId}/merge/preview` | `leads.merge` |
| `DELETE /api/v1/admin/leads/{id}` | `leads.delete` |

### Empresas

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/companies` | `companies.read` |
| `GET /api/v1/companies/duplicates` | `companies.read` |
| `POST /api/v1/companies/duplicates/preflight` | `companies.read` |
| `GET /api/v1/companies/{id}` | `companies.read` |
| `GET /api/v1/companies/{id}/important-dates` | `companies.read` |
| `POST /api/v1/companies/{id}/important-dates` | `companies.write` |
| `GET /api/v1/companies/{id}/overview` | `companies.read` |
| `GET /api/v1/companies/{companyId}/contacts` | `contacts.read` |
| `POST /api/v1/companies` | `companies.write` |
| `PUT /api/v1/companies/{id}` | `companies.write` |
| `POST /api/v1/companies/{id}/archive` | `companies.archive` |
| `POST /api/v1/companies/{id}/unarchive` | `companies.archive` |
| `POST /api/v1/companies/{winnerId}/merge` | `companies.merge` |
| `POST /api/v1/companies/{winnerId}/merge/preview` | `companies.merge` |

### Contatos

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/contacts` | `contacts.read` |
| `GET /api/v1/contacts/duplicates` | `contacts.read` |
| `POST /api/v1/contacts/duplicates/preflight` | `contacts.read` |
| `GET /api/v1/contacts/{id}` | `contacts.read` |
| `GET /api/v1/contacts/{id}/important-dates` | `contacts.read` |
| `POST /api/v1/contacts/{id}/important-dates` | `contacts.write` |
| `GET /api/v1/contacts/{id}/communication-preferences` | `contacts.read` |
| `GET /api/v1/contacts/{id}/communication-preferences/history` | `contacts.read` — historico imutavel; nada aqui e editado ou apagado |
| `GET /api/v1/contacts/{id}/communication-preferences/can-send` | `contacts.read` — o unico ponto que responde "pode enviar?" |
| `PUT /api/v1/contacts/{id}/communication-preferences` | `contacts.write` — idempotente: repetir o mesmo estado devolve `200` sem duplicar evidencia |
| `GET /api/v1/communication-automations` | `communication-automations.read` |
| `POST /api/v1/communication-automations` | `communication-automations.write` — nasce desligada |
| `GET /api/v1/communication-automations/{id}` | `communication-automations.read` |
| `PUT /api/v1/communication-automations/{id}` | `communication-automations.write` |
| `POST /api/v1/communication-automations/{id}/activate` | `communication-automations.write` — recusa com template inativo ou variavel que a automacao nao sabe preencher |
| `POST /api/v1/communication-automations/{id}/deactivate` | `communication-automations.write` |
| `GET /api/v1/communication-deliveries` | `communication-automations.read` — sem corpo e sem endereco |
| `POST /api/v1/communication-deliveries/{id}/retry` | `communication-automations.write` — so quando o proprio registro diz que e seguro |
| `GET /api/v1/communication-templates` | `communication-templates.read` — quem fala com o cliente precisa saber o que o sistema manda em nome dele |
| `POST /api/v1/communication-templates` | `communication-templates.write` — nasce inativo |
| `GET /api/v1/communication-templates/{id}` | `communication-templates.read` |
| `PUT /api/v1/communication-templates/{id}` | `communication-templates.write` — nome, categoria, canal e finalidade; o codigo nao muda porque as automacoes apontam para ele |
| `GET /api/v1/communication-templates/{id}/revisions` | `communication-templates.read` — nao depende de o template estar ativo |
| `POST /api/v1/communication-templates/{id}/revisions` | `communication-templates.write` — cria revisao nova; a anterior fica |
| `POST /api/v1/communication-templates/{id}/preview` | `communication-templates.read` — valores ficticios; nenhum dado de contato real e lido |
| `POST /api/v1/communication-templates/{id}/activate` | `communication-templates.write` |
| `POST /api/v1/communication-templates/{id}/deactivate` | `communication-templates.write` — desativa, nao apaga |
| `PUT /api/v1/important-dates/{id}` | `contacts.write` — a rota nao diz de quem e a data, e descobrir isso para escolher a capability faria a autorizacao depender de uma consulta ao banco. Vale porque todo papel com `contacts.write` tambem tem `companies.write`; `ImportantDateAuthorizationTests` falha se isso deixar de ser verdade |
| `DELETE /api/v1/important-dates/{id}` | `contacts.write` — desativa, nao apaga |
| `POST /api/v1/important-dates/{id}/reactivate` | `contacts.write` |
| `GET /api/v1/contacts/{id}/overview` | `contacts.read` |
| `POST /api/v1/contacts` | `contacts.write` |
| `PUT /api/v1/contacts/{id}` | `contacts.write` |
| `POST /api/v1/contacts/{winnerId}/merge` | `contacts.merge` |
| `POST /api/v1/contacts/{winnerId}/merge/preview` | `contacts.merge` |
| `DELETE /api/v1/contacts/{id}` | `contacts.delete` |

### Oportunidades

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/opportunities` | `opportunities.read` |
| `GET /api/v1/opportunities/board` | `opportunities.read` |
| `GET /api/v1/opportunities/{id}` | `opportunities.read` |
| `GET /api/v1/opportunities/{id}/overview` | `opportunities.read` |
| `GET /api/v1/opportunities/{id}/stage-history` | `opportunities.read` |
| `GET /api/v1/opportunities/{id}/commercial-summary` | `opportunities.read` |
| `GET /api/v1/opportunities/{id}/stakeholders` | `opportunities.read` |
| `POST /api/v1/opportunities/{id}/stakeholders` | `opportunities.write` |
| `PUT /api/v1/opportunities/{id}/stakeholders/{stakeholderId}` | `opportunities.write` |
| `DELETE /api/v1/opportunities/{id}/stakeholders/{stakeholderId}` | `opportunities.write` |
| `GET /api/v1/opportunities/{id}/terms` | `opportunities.read` |
| `POST /api/v1/opportunities/{id}/terms` | `opportunities.write` |
| `PUT /api/v1/opportunities/{id}/terms/{termId}` | `opportunities.write` |
| `DELETE /api/v1/opportunities/{id}/terms/{termId}` | `opportunities.write` |
| `POST /api/v1/opportunities` | `opportunities.write` |
| `PUT /api/v1/opportunities/{id}` | `opportunities.write` |
| `POST /api/v1/opportunities/{id}/move-stage` | `opportunities.move-stage` |
| `POST /api/v1/opportunities/{id}/mark-won` | `opportunities.close` |
| `POST /api/v1/opportunities/{id}/mark-lost` | `opportunities.close` |
| `POST /api/v1/opportunities/{id}/reopen` | `opportunities.close` |
| `DELETE /api/v1/opportunities/{id}` | `opportunities.delete` |

### Atividades

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/activities` | `activities.read` |
| `GET /api/v1/activities/my-agenda` | `activities.read` |
| `GET /api/v1/activities/{id}` | `activities.read` |
| `POST /api/v1/activities` | `activities.write` |
| `PUT /api/v1/activities/{id}` | `activities.write` |
| `POST /api/v1/activities/{id}/start` | `activities.write` |
| `POST /api/v1/activities/{id}/complete` | `activities.complete` |
| `POST /api/v1/activities/{id}/cancel` | `activities.write` |
| `DELETE /api/v1/activities/{id}` | `activities.delete` |

### Estimativas

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/estimates` | `estimates.read` |
| `GET /api/v1/estimates/{id}` | `estimates.read` |
| `POST /api/v1/opportunities/{opportunityId}/estimates` | `estimates.write` |
| `PUT /api/v1/estimates/{id}` | `estimates.write` |
| `POST /api/v1/estimates/{id}/clone` | `estimates.write` |
| `PUT /api/v1/estimates/{id}/lines/order` | `estimates.write` |
| `POST /api/v1/estimates/{id}/approve` | `estimates.approve` |
| `DELETE /api/v1/estimates/{id}` | `estimates.delete` |

### Propostas

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/proposals` | `proposals.read` |
| `GET /api/v1/proposals/{id}` | `proposals.read` |
| `GET /api/v1/proposals/{id}/document.html` | `proposals.export` |
| `GET /api/v1/proposals/{id}/document.pdf` | `proposals.export` |
| `POST /api/v1/opportunities/{opportunityId}/proposals` | `proposals.write` |
| `POST /api/v1/proposals/from-estimate` | `proposals.write` |
| `PUT /api/v1/proposals/{id}` | `proposals.write` |
| `POST /api/v1/proposals/{id}/send` | `proposals.send` |
| `POST /api/v1/proposals/{id}/accept` | `proposals.decide` |
| `POST /api/v1/proposals/{id}/reject` | `proposals.decide` |
| `POST /api/v1/proposals/{id}/revisions` | `proposals.write` |
| `POST /api/v1/proposals/{id}/cancel` | `proposals.decide` |
| `DELETE /api/v1/proposals/{id}` | `proposals.delete` |
| `POST /api/v1/proposals/{id}/restore` | `proposals.delete` |
| `GET /api/v1/commercial-agreements/{id}` | `proposals.read` |
| `GET /api/v1/opportunities/{opportunityId}/commercial-agreement` | `proposals.read` |
| `PUT /api/v1/commercial-agreements/{id}/legal-document` | `proposals.write` |
| `POST /api/v1/proposals/{id}/share-link` | `proposals.send` |
| `GET /api/v1/proposals/{id}/share-link` | `proposals.read` |
| `DELETE /api/v1/proposals/{id}/share-link` | `proposals.send` |
| `GET /api/v1/public/proposals/{token}` | — (link público; token + rate limit) |
| `GET /api/v1/public/proposals/{token}/document.html` | — (link público; token + rate limit) |
| `POST /api/v1/public/proposals/{token}/accept` | — (link público; token + rate limit) |
| `POST /api/v1/public/proposals/{token}/reject` | — (link público; token + rate limit) |
| `GET /api/v1/opportunities/{opportunityId}/proposals/versions` | `proposals.read` |

### Anexos, notas e timeline

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/attachments` | `attachments.read` |
| `GET /api/v1/attachments/policy` | `attachments.read` |
| `GET /api/v1/attachments/{id}/content` | `attachments.download` |
| `POST /api/v1/attachments/metadata` | `attachments.write` |
| `POST /api/v1/attachments/upload` | `attachments.write` |
| `GET /api/v1/notes` | `notes.read` |
| `POST /api/v1/notes` | `notes.write` |
| `GET /api/v1/timeline` | `timeline.read` |
| `POST /api/v1/opportunities/{opportunityId}/timeline-events` | `timeline.write` |

### Notificacoes

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/notifications` | `notifications.read-own` |
| `GET /api/v1/notifications/preferences` | `notifications.read-own` |
| `POST /api/v1/notifications/{id}/mark-read` | `notifications.manage-own` |
| `POST /api/v1/notifications/mark-all-read` | `notifications.manage-own` |
| `PUT /api/v1/notifications/preferences/{category}` | `notifications.manage-own` |

### Catalogo comercial

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/service-catalog` | `catalog.read` |
| `GET /api/v1/service-catalog/{id}` | `catalog.read` |
| `POST /api/v1/service-catalog` | `catalog.write` |
| `PUT /api/v1/service-catalog/{id}` | `catalog.write` |
| `POST /api/v1/service-catalog/{id}/activate` | `catalog.write` |
| `DELETE /api/v1/service-catalog/{id}` | `catalog.delete` |
| `POST /api/v1/service-catalog/{id}/deactivate` | `catalog.write` |
| `GET /api/v1/labor-roles` | `catalog.read` |
| `GET /api/v1/labor-roles/{id}` | `catalog.read` |
| `POST /api/v1/labor-roles` | `catalog.write` |
| `PUT /api/v1/labor-roles/{id}` | `catalog.write` |
| `POST /api/v1/labor-roles/{id}/deactivate` | `catalog.write` |
| `POST /api/v1/labor-roles/{id}/activate` | `catalog.write` |
| `DELETE /api/v1/labor-roles/{id}` | `catalog.delete` |
| `GET /api/v1/rate-card` | `catalog.read` |
| `GET /api/v1/rate-card/current` | `catalog.read` |
| `GET /api/v1/rate-card/{id}` | `catalog.read` |
| `POST /api/v1/rate-card` | `catalog.write` |
| `PUT /api/v1/rate-card/{id}` | `catalog.write` |
| `POST /api/v1/rate-card/{id}/close` | `catalog.write` |
| `DELETE /api/v1/rate-card/{id}` | `catalog.delete` |
| `GET /api/v1/pricing-templates` | `catalog.read` |
| `GET /api/v1/pricing-templates/{id}` | `catalog.read` |
| `POST /api/v1/pricing-templates` | `catalog.write` |
| `PUT /api/v1/pricing-templates/{id}` | `catalog.write` |
| `POST /api/v1/pricing-templates/{id}/deactivate` | `catalog.write` |
| `POST /api/v1/pricing-templates/{id}/activate` | `catalog.write` |

### Configuracao do funil

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/opportunity-stages` | `pipeline-config.read` |
| `GET /api/v1/opportunity-stages/{id}` | `pipeline-config.read` |
| `POST /api/v1/opportunity-stages` | `pipeline-config.write` |
| `PUT /api/v1/opportunity-stages/{id}` | `pipeline-config.write` |
| `POST /api/v1/opportunity-stages/reorder` | `pipeline-config.write` |
| `POST /api/v1/opportunity-stages/{id}/activate` | `pipeline-config.write` |
| `POST /api/v1/opportunity-stages/{id}/deactivate` | `pipeline-config.write` |
| `DELETE /api/v1/opportunity-stages/{id}` | `pipeline-config.delete` |
| `GET /api/v1/opportunity-categories` | `pipeline-config.read` |
| `GET /api/v1/opportunity-categories/{id}` | `pipeline-config.read` |
| `POST /api/v1/opportunity-categories` | `pipeline-config.write` |
| `PUT /api/v1/opportunity-categories/{id}` | `pipeline-config.write` |
| `POST /api/v1/opportunity-categories/{id}/deactivate` | `pipeline-config.write` |
| `POST /api/v1/opportunity-categories/{id}/activate` | `pipeline-config.write` |
| `DELETE /api/v1/opportunity-categories/{id}` | `pipeline-config.delete` |

### Origens comerciais

De onde o negocio veio. Usa as capabilities de configuracao do funil, e nao um par
proprio: uma capability por tabela de referencia produz a lista de trinta permissoes que
ninguem sabe atribuir, e quem configura etapa e categoria e quem configura origem.

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/commercial-sources` | `pipeline-config.read` |
| `GET /api/v1/commercial-sources/{id}` | `pipeline-config.read` |
| `POST /api/v1/commercial-sources` | `pipeline-config.write` |
| `PUT /api/v1/commercial-sources/{id}` | `pipeline-config.write` |
| `POST /api/v1/commercial-sources/{id}/deactivate` | `pipeline-config.write` |
| `POST /api/v1/commercial-sources/{id}/activate` | `pipeline-config.write` |
| `DELETE /api/v1/commercial-sources/{id}` | `pipeline-config.delete` |

### Motivos comerciais

Por que a oportunidade foi perdida, por que o lead foi desqualificado. Catalogos separados,
mesmas capabilities de configuracao comercial.

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/opportunity-loss-reasons` | `pipeline-config.read` |
| `GET /api/v1/opportunity-loss-reasons/{id}` | `pipeline-config.read` |
| `POST /api/v1/opportunity-loss-reasons` | `pipeline-config.write` |
| `PUT /api/v1/opportunity-loss-reasons/{id}` | `pipeline-config.write` |
| `POST /api/v1/opportunity-loss-reasons/{id}/deactivate` | `pipeline-config.write` |
| `POST /api/v1/opportunity-loss-reasons/{id}/activate` | `pipeline-config.write` |
| `DELETE /api/v1/opportunity-loss-reasons/{id}` | `pipeline-config.delete` |
| `GET /api/v1/lead-disqualification-reasons` | `pipeline-config.read` |
| `GET /api/v1/lead-disqualification-reasons/{id}` | `pipeline-config.read` |
| `POST /api/v1/lead-disqualification-reasons` | `pipeline-config.write` |
| `PUT /api/v1/lead-disqualification-reasons/{id}` | `pipeline-config.write` |
| `POST /api/v1/lead-disqualification-reasons/{id}/deactivate` | `pipeline-config.write` |
| `POST /api/v1/lead-disqualification-reasons/{id}/activate` | `pipeline-config.write` |
| `DELETE /api/v1/lead-disqualification-reasons/{id}` | `pipeline-config.delete` |

### Paineis, busca, auditoria, LGPD e usuarios

| Endpoint | Capability |
| --- | --- |
| `GET /api/v1/crm/overview` | `crm.read` |
| `GET /api/v1/crm/my-work` | `crm.read` |
| `GET /api/v1/crm/work-queue` | `crm.read` |
| `GET /api/v1/analytics/pipeline` | `crm.read` |
| `GET /api/v1/analytics/conversion` | `crm.read` |
| `GET /api/v1/search` | `search.read` **abre a caixa, nao o conteudo** — ver abaixo |
| `GET /api/v1/audit-logs` | `audit.read` |
| `GET /api/v1/audit-logs/{id}` | `audit.read` |
| `GET /api/v1/lgpd/retention-policies` | `lgpd.read` |
| `GET /api/v1/lgpd/data-subjects/export` | `lgpd.export` |
| `POST /api/v1/lgpd/anonymize` | `lgpd.anonymize` |
| `GET /api/v1/users` | `users.read` |
| `GET /api/v1/users/{id}` | `users.read` |
| `GET /api/v1/users/{id}/access` | `users.read` |
| `POST /api/v1/users` | `users.write` |
| `PUT /api/v1/users/{id}` | `users.write` |
| `POST /api/v1/users/{id}/activate` | `users.write` |
| `POST /api/v1/users/{id}/deactivate` | `users.write` |
| `POST /api/v1/users/{id}/reset-password` | `users.reset-password` — emite link de definicao de senha e encerra as sessoes ativas; nao recebe senha |
| `DELETE /api/v1/users/{id}` | `users.delete` |

#### A busca global filtra por fonte, nao so na porta

`search.read` e concedida a todos os papeis: ela decide se a caixa de busca existe, nao o que
ela devolve. Cada fonte consultada exige a capability da tela correspondente, e o tipo negado
nem chega a ser consultado:

| Tipo devolvido | Capability exigida |
| --- | --- |
| `Lead` | `leads.read` |
| `Company` | `companies.read` |
| `Contact` | `contacts.read` |
| `Opportunity` | `opportunities.read` |
| `Estimate` | `estimates.read` |
| `Proposal` | `proposals.read` |
| `User` | `users.read` |
| `ServiceCatalogItem`, `LaborRole`, `PricingTemplate`, `RateCard` | `catalog.read` |
| `OpportunityStage`, `OpportunityCategory` | `pipeline-config.read` |

A empresa tambem e encontravel pelo nome de quem trabalha nela, mas so para quem tem
`contacts.read`: a explicacao do match (`matches`) revela o nome do contato, e ela nao pode ser
a porta dos fundos daquela capability.

Os tipos pulados voltam em `skippedForPermission`, para a tela poder dizer "voce nao tem acesso
a esse tipo" em vez de fingir que nao existe nada com aquele nome — silencio e indistinguivel
de ausencia, e leva o usuario a concluir que o registro sumiu.

A traducao de papeis para capabilities acontece no controller, com `RoleCapabilityMatrix`, e nao
dentro do modulo de busca: duplica-la la criaria uma segunda resposta para "quem pode ver o
que", e a mais permissiva venceria no dia em que as duas divergissem.

### Autenticacao

| Endpoint | Autorizacao |
| --- | --- |
| `POST /api/v1/auth/login` | _publico_ (rate limit `auth-login`) |
| `POST /api/v1/auth/refresh` | _publico_, valida o refresh cookie (rate limit `auth-refresh`) |
| `POST /api/v1/auth/forgot-password` | _publico_ (rate limit `auth-sensitive`) |
| `POST /api/v1/auth/reset-password` | _publico_, valida o token (rate limit `auth-sensitive`) |
| `POST /api/v1/auth/request-access` | _publico_ (rate limit `auth-sensitive`) |
| `POST /api/v1/auth/logout` | _publico_, apenas limpa o cookie |
| `POST /api/v1/auth/email-change-request` | autenticado, sobre a propria conta |
| `GET /api/v1/auth/me` | autenticado, sobre a propria conta |
| `GET /api/v1/auth/admin-check` | papel `Admin`. Sonda de papel, nao de capability: a pergunta e "sou Admin?" e a resposta e o proprio status — `204` ou `403`. |
| `GET /api/v1/whatsapp/webhook` | _publico_ por desenho (verificacao da Meta): exige `hub.verify_token` correto, rate limit `whatsapp-webhook`; `404` com o robo desligado |
| `POST /api/v1/whatsapp/webhook` | _publico_ por desenho (chamada da Meta): exige assinatura `X-Hub-Signature-256` valida do corpo bruto, limite de 256 KB, rate limit `whatsapp-webhook`; `404` com o robo desligado |

## 403 ou 404

Conforme `docs/api-standards.md`:

- **`403`** quando o usuario **pode saber** que o recurso existe: falta a capability para a
  acao, mas o recurso esta dentro do escopo de leitura dele.
- **`404`** quando revelar a existencia ja seria vazamento: recurso fora do escopo de
  ownership. Responder `403` ali confirmaria que aquele GUID existe, e um `404` para GUID
  inexistente e um `403` para GUID alheio transformam a API em oraculo de enumeracao.

Ou seja: `403` fala de **acao**, `404` fala de **visibilidade**.

## Diferencas em relacao ao que esta implementado hoje

Esta matriz e a decisao; `Leads_API#22` a aplica. As diferencas deliberadas em relacao as
policies atuais (`AdminOnly`, `ComercialOrAdmin`, `ComercialManagerOrAdmin`, `ReadAccess`):

| Onde | Hoje | Matriz | Por que |
| --- | --- | --- | --- |
| `POST /notifications/{id}/mark-read` | `ReadAccess` | `notifications.manage-own`, escopo `mine` | Mutation sob politica de leitura; e preciso separar "e leitura" de "e o proprio usuario". |
| `PUT /notifications/preferences/{category}` | — | `notifications.manage-own`, escopo `mine`, e o catalogo recusa desligar categoria obrigatoria | Preferencia e escolha pessoal, mas nao alcanca alerta de seguranca da propria conta: quem consegue silencia-lo perde o aviso que existe para proteje-lo, e o atacante ganha silencio de graca. |
| `GET /audit-logs` | `Roles = Admin,GestorComercial,Leitura` | `audit.read` (Admin, Gestor) | Unico endpoint por papel cru, e o unico que da a um papel de consulta o historico tecnico com antes/depois. |
| `GET /proposals/{id}/document.html` | `ReadAccess` | `proposals.export` | O mesmo conteudo do `.pdf`, que ja exigia `ComercialOrAdmin`. Dois endpoints sobre o mesmo dado discordavam; **a matriz fica com o mais estrito**. |
| `DELETE /opportunities/{id}`, `DELETE /estimates/{id}`, `DELETE /activities/{id}` | `ComercialOrAdmin` sobre qualquer registro | escopo `mine` para `Comercial` | Apagar e o unico caminho sem volta pela interface. |
| `DELETE /rate-card/{id}` | `ComercialOrAdmin` | `catalog.delete` (Admin, Gestor) | Tabela de precos e base de estimativa historica. |
| `POST /companies/{winnerId}/merge`, `/contacts/{winnerId}/merge`, `/admin/leads/{winnerId}/merge` | `ComercialOrAdmin` | `*.merge` (Admin, Gestor) | Consolidacao que o usuario nao desfaz. |
| `DELETE /admin/leads/{id}`, `DELETE /contacts/{id}` | `AdminOnly` | `leads.delete` / `contacts.delete` (Admin, Gestor) | Alinha com os demais destrutivos: o gestor responde pela operacao. |
| `GET /lgpd/retention-policies` | `AdminOnly` | `lgpd.read` | Mesmo alcance de hoje, com nome proprio: politica de retencao nao e a mesma decisao que anonimizar. |

Nenhuma diferenca amplia acesso, com uma excecao explicita: `leads.delete` e
`contacts.delete` passam de `Admin` para `Admin + GestorComercial`, em troca de os demais
destrutivos deixarem de estar ao alcance de `Comercial` sobre registro alheio. O saldo e
mais restritivo.
