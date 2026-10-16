# AuditLog

O que aconteceu com um registro, quem fez e quando. Log tecnico, de seguranca e de
conformidade — **nao** e o historico comercial que o usuario le.

Codigo: `Domain/Audit/AuditLog.cs`, `Application/Audit/{AuditActions,AuditActionPolicy,AuditPayload}.cs`,
`Infrastructure/Audit/{AuditWriter,AuditLogReader}.cs`.

## Audit nao e Timeline

| | AuditLog | Timeline |
| --- | --- | --- |
| Para quem | administrador, seguranca, conformidade | usuario comercial |
| Responde | "quem mudou este campo, quando, de que valor para qual" | "o que aconteceu com este cliente" |
| Cobre | login, permissao, exclusao, exportacao, alteracao de campo | contato feito, proposta enviada, etapa movida |
| Retencao | permanente | permanente |
| Formato | antes/depois em JSON | evento legivel |

Sao dois registros com publicos e perguntas diferentes. Misturar os dois faz o audit virar
uma interface comercial mal escrita **e** a timeline virar um log tecnico ilegivel — cada
um deixando de servir para o que existe.

## O que toda entrada tem

| Campo | Observacao |
| --- | --- |
| `occurredAt` | UTC, sempre |
| `actorUserId` / `actorEmail` | quem fez; nulo quando a acao e do sistema |
| `action` | uma constante de `AuditActions` |
| `entityType` / `entityId` | sobre o que |
| `requestId` | o `X-Request-Id` da requisicao |
| `traceId` | o **mesmo** `TraceIdentifier` que o log operacional publica |
| `ip` / `userAgent` | so nas acoes que registram origem (abaixo) |
| `oldValuesJson` / `newValuesJson` | apenas os campos que mudaram |
| `metadataJson` | contexto da acao |

`requestId` e `traceId` sao a ponte para `docs/observability.md`: com o id que o usuario ve
na tela de erro, o log diz o que o sistema respondeu e o audit diz o que foi gravado.

## Antes/depois: so o que mudou

`AuditPayload.Diff` compara os dois lados e guarda **apenas os campos diferentes**. Guardar
o DTO inteiro duas vezes transformava "quem mexeu no dono desta oportunidade" numa leitura
de dois blocos de JSON quase iguais — e multiplicava o tamanho da tabela que mais cresce.

Update que nao mudou campo nenhum grava payload vazio: um par de JSON identico so faz o
leitor procurar a diferenca que nao existe.

Os nomes de campo sao uniformizados em camelCase antes de comparar. Um lado costuma chegar
como objeto e o outro como string ja montada, e sem uniformizar `Name` e `name` seriam
campos diferentes — **todo** update apareceria como se tivesse mudado tudo.

Campo de texto longo e cortado em 512 caracteres. Corpo de e-mail e HTML de proposta nao
pertencem ao audit: o que importa e que mudaram.

## O que nunca entra

`AuditPayload` aplica `SensitiveData` a **todo** payload, inclusive ao que ja chega
serializado. A barreira fica no writer, e nao em cada chamada, porque audit **nao
rotaciona**: um segredo que escape uma vez nao expira em trinta dias — vira linha
permanente.

- **Segredo sai.** Campo cujo nome contenha `password`, `token`, `secret`, `authorization`,
  `hash`, `credential` e afins vira `[redacted]`. A comparacao do diff acontece **antes**
  da redaction, entao "a chave foi rotacionada" continua registrado — sem os valores.
- **Dado pessoal fica.** O e-mail que mudou de X para Y *e* o fato auditado; redigir
  tornaria o audit inutil justamente no caso LGPD, que e um dos motivos de ele existir.
  Quem pode ler audit e decisao de `permission-matrix.md`, nao do serializer.
- **Conteudo binario nunca entra.** Anexo e registrado por nome, tipo, tamanho e checksum.

## Origem (IP e user agent)

Registrados **apenas** nas acoes listadas em `AuditActionPolicy`: autenticacao e bloqueio,
administracao de acesso, leitura sensivel e LGPD, consolidacao e exclusao.

IP em toda linha transformaria a tabela que mais cresce num historico de localizacao de
cada usuario — que ninguem pediu, ninguem le e a LGPD tem opiniao a respeito. Em compensacao,
onde "de onde veio esta tentativa" e a propria investigacao, o dado precisa estar la.

A lista e nominal: acao nova nao ganha origem por descuido, e tirar origem de uma acao que
precisa dela exige apagar uma linha.

## Cobertura

As acoes criticas, todas com evento proprio em `AuditActions`:

| Grupo | Acoes |
| --- | --- |
| Autenticacao | `Login`, `LoginBlocked`, `EmailChangeRequest`, `AdminCheck` |
| Acesso | `UserCreate`, `UserUpdate`, `UserActivate`, `UserDeactivate`, `UserDelete`, `UserResetPassword` |
| Dado pessoal | `LeadSensitiveRead`, `SensitiveDataPurged`, `LgpdDataSubjectExport`, `LgpdAnonymize` |
| Consolidacao | `LeadMerge`, `CompanyMerge`, `ContactMerge`, `DuplicateSearch` |
| Exclusao e arquivamento | `LeadDelete`, `ContactDelete`, `OpportunityDelete`, `ActivityDelete`, `EstimateDelete`, `RateCardDelete`, `CompanyArchive`, `CompanyUnarchive` |
| Funil | `OpportunityMoveStage`, `OpportunityMarkWon`, `OpportunityMarkLost`, `OpportunityReopen`, `LeadAssignOwner`, `LeadQualify` |
| Proposta | `ProposalCreate`, `ProposalUpdate`, `ProposalSend`, `ProposalAccept`, `ProposalReject`, `ProposalRevision`, `ProposalPdfArchive` (`ProposalReturnToDraft` permanece no catálogo pelos registros antigos; a operação não existe mais — ver #60) |

Mudanca de responsavel e de valor aparece pelo antes/depois do `*Update` correspondente —
com o diff, sao exatamente os campos que ficam no payload.

## Consulta

`GET /api/v1/audit-logs` exige a capability `audit.read` (Admin e Gestor Comercial).
Filtros: `action`, `entityType`, `entityId`, `actorUserId`, `from`, `to`, com paginacao e
ordenacao.

Perguntas tipicas:

| Pergunta | Filtro |
| --- | --- |
| "Quem apagou esta oportunidade?" | `action=OpportunityDelete&entityId=<id>` |
| "O que este usuario fez ontem?" | `actorUserId=<id>&from=...&to=...` |
| "Alguem exportou dados deste titular?" | `action=LgpdDataSubjectExport` e o hash do e-mail em `entityId` |
| "Esta empresa foi consolidada?" | `action=CompanyMerge&entityId=<id>` |

## Retencao

**O audit nao e apagado por rotina.** E o registro que responde a auditoria e a titular de
dados; expirar por idade destruiria a resposta antes de a pergunta chegar.

Isso significa que a tabela cresce sem teto, e a estrategia de tamanho e a que ja esta
aplicada: payload so com o que mudou, texto cortado em 512 caracteres, origem so onde
importa.

Quando o volume exigir arquivamento, ele sera uma Issue propria, com particionamento ou
tabela fria — nunca `DELETE` por idade dentro de uma migration. Nenhuma rotina deste
repositorio apaga AuditLog.

A anonimizacao LGPD (`LgpdAnonymize`) trata o **dado pessoal nos registros de negocio**; a
entrada de audit que registra a anonimizacao permanece, porque ela e a prova de que a
solicitacao foi atendida.
