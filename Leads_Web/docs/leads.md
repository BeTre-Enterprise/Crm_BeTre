# Leads administrativos e qualificação

A FE-008 implementa a operação administrativa de leads em:

```text
/app/leads
/app/leads/new
/app/leads/:id
/app/leads/:id/edit
```

## Lista

A listagem usa query params para filtros, paginação e ordenação:

```text
status
from
to
source
service
company
ownerId
page
pageSize
sortBy
sortDir
```

`ownerId` aparece na UI apenas para `Admin`.

## Detalhe

O detalhe exibe dados principais, mensagem, marketing/consentimento, status e owner.

Dados técnicos sensíveis, como IP e user-agent, são solicitados com `includeSensitive=true` somente para `Admin`. Para outros papéis, a tela mostra um aviso de restrição sem quebrar a operação.

## Operação

Usuários com escrita (`Admin`, `Comercial`) podem:

- editar lead
- atribuir owner
- marcar como processado
- descartar com motivo
- abrir wizard de qualificação
- executar merge

`Leitura` vê dados permitidos e duplicados, mas não vê ações de escrita.

## Qualificação

O wizard de qualificação conduz três blocos:

1. company
2. contact
3. opportunity

O fluxo usa `POST /api/v1/admin/leads/{id}/qualify` e permite informar IDs existentes quando houver vínculo já conhecido, ou criar novos dados mínimos a partir do lead.

## Duplicados e merge

O painel de duplicados usa:

- `GET /api/v1/admin/leads/duplicates`
- `POST /api/v1/admin/leads/{winnerId}/merge`

O lead aberto é tratado como vencedor. O candidato selecionado é o perdedor e o merge exige confirmação.

## Estados

A feature usa shared components para:

- loading
- erro
- empty state
- tabela/paginação
- confirmação sensível
- badges de status

Falhas de ações usam toast global e tratamento padrão dos interceptors.
