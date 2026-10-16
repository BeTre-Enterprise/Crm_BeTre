# Proposals e fechamento comercial

## Rotas

- `/app/proposals`: lista operacional de proposals.
- `/app/proposals/new?opportunityId={id}`: cria proposal para uma opportunity.
- `/app/proposals/new?estimateId={id}`: cria proposal a partir de uma estimate aprovada/draft suportada pela API.
- `/app/proposals/:id`: detalhe, pricing e ações de fechamento.
- `/app/proposals/:id/edit`: edição de draft.

## Fluxo

Proposals representam o contrato comercial enviado ao cliente. A UI mantém o cálculo como responsabilidade do backend: o frontend envia itens e campos comerciais, e exibe o snapshot retornado em `TotalCost`, `GrossPrice`, `Discount`, `Adjustment` e `FinalPrice`.

Status usados na interface:

- `Draft`: pode editar e enviar.
- `Sent`: pode aceitar ou rejeitar.
- `Accepted`: fechamento registrado; a opportunity associada é apresentada como ganha quando a API retorna o novo estado.
- `Rejected`: motivo comercial visível; a opportunity pode continuar aberta ou ser marcada como perdida conforme a opção usada no reject.
- `Expired`: status de leitura, sem ação de fechamento pela UI.

## Lista

A lista suporta filtro por opportunity e status, com paginação, ordenação e query params. O botão de nova proposal aparece somente para `Admin` e `Comercial`.

## Detalhe

O detalhe destaca:

- status e versão da proposal;
- contexto da opportunity;
- validade;
- impacto comercial esperado;
- itens comerciais;
- resumo financeiro;
- notas, motivo de rejeição e painéis de timeline/notas/anexos.

## Create e from-estimate

Criar para opportunity usa o formulário completo com `OpportunitySelect`, validade, moeda, markup, desconto, ajuste e itens.

Criar a partir de estimate usa o endpoint `from-estimate` para preservar o snapshot comercial definido no backend. A UI não tenta reconstruir o preço da estimate.

## Send, accept e reject

- `send`: move draft para enviada.
- `accept`: registra aceite e sincroniza a opportunity como `Won` conforme regra do backend.
- `reject`: exige motivo obrigatório e permite marcar a opportunity como `Lost` quando a regra for selecionada.

Erros de estado, permissão e concorrência seguem o tratamento global de interceptors/toasts e o `FormErrorMapper` nos formulários.

## RBAC

- `Admin`: consulta e executa ações de escrita/fechamento.
- `Comercial`: consulta e executa ações de escrita/fechamento.
- `Leitura`: consulta, sem botões de criar, editar, enviar, aceitar ou rejeitar.

Autorização definitiva permanece no backend.
