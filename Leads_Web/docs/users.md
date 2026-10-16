# Gestao de usuarios

A area administrativa `/app/users` convida pessoas para o CRM, ajusta papeis e mostra o
acesso efetivo de cada conta.

## Fluxo

- `/app/users`: lista com busca por nome/e-mail, filtro de papel e de status.
- `/app/users/new`: **convite**. Nome, e-mail (digitado duas vezes) e papeis. Nao ha campo
  de senha.
- `/app/users/:id`: detalhe, acesso efetivo, historico de acesso e acoes de ciclo de vida.
- `/app/users/:id/edit`: atualiza nome, e-mail e papeis.

## Permissoes

A feature exige `users.read`, aplicada pelo `capabilityGuard`; o item de menu declara a
mesma capability. Hoje, so `Admin` a recebe na matriz do backend.

Cada acao da tela pergunta pela propria capability:

| Acao                                | Capability             |
| ----------------------------------- | ---------------------- |
| Convidar, editar, ativar, desativar | `users.write`          |
| Reemitir acesso                     | `users.reset-password` |
| Excluir                             | `users.delete`         |
| Historico de acesso                 | `audit.read`           |

## Convite em vez de senha inicial

O administrador nao escolhe, nao ve e nao transmite senha. `POST /api/v1/users` cria a
conta e o backend envia um link de uso unico, com validade curta, para o e-mail informado;
quem define a senha e o titular.

Senha escolhida por administrador precisa chegar ao usuario por algum canal — e-mail,
mensagem, papel — e fica la, legivel, para sempre. E a mesma razao pela qual "Reemitir
acesso" (`POST /api/v1/users/{id}/reset-password`) tambem nao devolve o link: ele pertence
a quem recebe. A resposta diz apenas para qual e-mail foi enviado, quando expira e quantas
sessoes cairam.

Por isso o e-mail e digitado duas vezes na criacao: ele e o unico caminho ate a conta, e um
erro de digitacao manda o link para outra pessoa — ou para lugar nenhum, e o convidado nunca
entra.

## Papel e capability

O papel e o cargo; a capability e a acao. Cada papel concede um conjunto de capabilities, e
e a capability — nao o papel — que a API verifica a cada chamada.

O painel **Acesso efetivo** (`GET /api/v1/users/{id}/access`) lista o que a conta pode
fazer, agrupado por recurso, com o nome legivel de cada acao, o escopo quando ele restringe
(`somente os proprios registros`) e o nome do contrato ao lado, para conferencia. A lista
vem da matriz do backend; o Frontend nao a deriva do papel.

`src/app/core/auth/capability-catalog.ts` guarda os rotulos, e um teste compara o catalogo
com o enum `Capability` do contrato nos dois sentidos: capability nova sem rotulo apareceria
crua na tela, e rotulo orfao sobreviveria a uma capability removida.

## Historico de acesso

O painel **Mudancas de acesso** mostra papeis, status e reemissao em frases: "Papeis
alterados de Comercial para Admin", "Acesso desativado".

Ele sai da auditoria — e la que o backend registra a mudanca — mas **nao e a auditoria**. O
`AuditLog` guarda before/after, IP, request id e trace: material tecnico e de compliance,
para reconstituir um incidente. Aqui a pergunta e outra: quem podia o que, e desde quando.
`UserUpdate` que so renomeia ou corrige e-mail nao aparece; continua na auditoria, que e onde
mora.

Sem `audit.read`, o painel diz que o historico nao faz parte daquele acesso, em vez de
parecer vazio.

## Ciclo de vida

- **Ativar / desativar** exigem confirmacao. Desativar bloqueia o acesso sem apagar
  historico, responsabilidade sobre registros ou auditoria. O backend recusa desativar o
  ultimo admin ativo, e a confirmacao avisa disso antes.
- **Mudanca de papel Admin** — conceder ou revogar — pede confirmacao propria, com o efeito
  descrito. Trocas dentro da operacao comercial passam direto: confirmar tudo treina o
  administrador a clicar em "Confirmar" sem ler.
- **Excluir** e o caminho estreito. A tela ja diz por que a acao esta indisponivel, com o
  caminho que resta, quando o alvo e a propria conta ou tem papel Admin. Conta com historico
  no CRM tambem e recusada pela API, que responde o que prende o registro — e ai a saida e
  redistribuir ou desativar. Apagar quem assinou uma proposta nao apaga o passado: deixa o
  passado sem autor.

## Separacao de responsabilidades

Esta feature e gestao administrativa. Seletores de usuario para owner, filtros e formularios
comerciais continuam separados em servicos/componentes de lookup, sem misturar com o modulo
admin.
