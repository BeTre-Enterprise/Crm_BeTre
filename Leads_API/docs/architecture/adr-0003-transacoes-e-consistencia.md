# ADR-0003 — Transações, unidade de trabalho, concorrência e idempotência

- **Status:** Aceita
- **Epic:** E01 (define), E05 / E07 / E09 / E10 (consomem)
- **Issue:** Leads_API#16

## Contexto

A evolução adiciona fluxos com efeito colateral relevante e risco real de repetição:
conversão de Lead, mudança de estágio de Oportunidade, envio e aceite de Proposta,
recálculo de Estimativa, automações de relacionamento. Hoje já existem `IUnitOfWork`,
`ConcurrencyGuard` e `RowVersion` em parte das entidades, mas o uso não é uniforme.

## Decisão

### 1. Uma operação de negócio = uma transação

O limite transacional é o **método público do serviço de Application** que representa a
intenção do usuário. Dentro dele:

- todas as mutações passam pelo mesmo `LeadsDbContext` (escopo por requisição);
- há **um único** `SaveChangesAsync` via `IUnitOfWork`, ao final;
- nenhum repositório chama `SaveChangesAsync` por conta própria.

Repositórios adicionam/removem entidades e consultam; **quem confirma é o serviço**.

Quando a operação precisa de mais de um `SaveChanges` por limitação técnica real (ex.:
obter uma identidade gerada antes de compor o próximo passo), o serviço envolve o conjunto
em `IUnitOfWork.ExecuteInTransactionAsync`, que abre uma transação explícita quando o
provider é relacional e é transparente para o provider in-memory usado nos testes.

### 2. Efeitos colaterais entram na mesma transação; integrações externas, não

| Efeito | Dentro da transação? |
| --- | --- |
| Escrita no agregado principal | Sim |
| Fato de timeline, notificação interna, AuditLog | Sim |
| Escrita de metadado de anexo | Sim |
| Gravação do binário do arquivo em storage | Não — ver [ADR-0005](adr-0005-arquivos-e-documentos.md) |
| Envio de e-mail / chamada a provider externo | Não — ver [ADR-0007](adr-0007-providers-externos.md) |

Chamadas externas nunca acontecem com a transação aberta. Ou o efeito externo é agendado
para depois do commit, ou é executado por um scheduler idempotente que lê o estado
persistido.

### 3. Concorrência otimista é a regra para agregados editáveis

Todo agregado que um usuário edita por formulário deve ter `RowVersion` (`rowversion` no
SQL Server), exposto como `rowVersion` no DTO e devolvido no update.

Cobertura atual: `Company`, `Contact`, `Opportunity`, `Estimate`, `Proposal`
(e `LoginLockout`, por motivo de segurança). `Lead` e `Activity` ainda **não** têm — a
lacuna é fechada por `Leads_API#31`, com migration aditiva. Nenhum agregado novo criado
durante a evolução nasce sem `RowVersion`.

- O cliente devolve o `rowVersion` que recebeu.
- O serviço valida com `ConcurrencyGuard.EnsureMatches` **antes** de aplicar mudanças.
- Divergência → `ConflictException` → HTTP **409** com `code = "concurrency_conflict"`.

`rowVersion` ausente ou vazio é tratado como "cliente legado que não envia versão" e
**não** bloqueia a escrita hoje. Endurecer isso para 409 obrigatório é uma decisão de
janela de compatibilidade, tomada por Issue, nunca silenciosamente.

Para reordenações e operações em lote (composição de estimativa, board de pipeline), a
versão validada é a do **agregado raiz**, não a de cada filho.

### 4. Idempotência de operações de lifecycle

Operações que mudam estado de forma irreversível ou com efeito externo — conversão de
Lead, envio de Proposta, aceite/rejeição, geração de PDF, disparo de automação — seguem
**idempotência por estado**, não por chave de requisição:

1. o serviço lê o estado atual do agregado;
2. se o estado alvo já foi atingido pelo mesmo insumo, a operação **retorna o resultado
   existente** com `200`, sem duplicar efeito e sem lançar erro;
3. se o estado atual é incompatível com a transição pedida, lança `ConflictException`
   → **409**, com `code` semântico (`lead_already_converted`, `proposal_not_draft`, …).

Isso significa que "converter duas vezes o mesmo lead" devolve a mesma oportunidade, e não
cria uma segunda. A garantia é reforçada no banco por unique constraint ou por FK
apontando para o registro resultante, não apenas por checagem em memória.

Uma chave de idempotência explícita (`Idempotency-Key`) só é introduzida se aparecer um
fluxo em que o estado não é suficiente para reconhecer a repetição — por exemplo, um
endpoint público chamado por terceiros. Não é o padrão.

### 5. Nível de isolamento e locks

Usamos o padrão do SQL Server (`READ COMMITTED`). Não elevamos isolamento nem usamos hints
de lock para resolver corrida: a corrida é resolvida por `RowVersion`, por constraint de
unicidade no banco, ou por reler-e-reagir. Transações longas e transações que envolvem I/O
externo são proibidas.

### 6. Exceções são o canal de erro de negócio

A `Application` sinaliza falha por exceção tipada, não por código de retorno:
`DomainException` (regra de domínio), `ValidationException` (entrada),
`ConflictException` (estado/concorrência), `UnauthorizedAccessException` (autorização).
O mapeamento para HTTP é único e centralizado no `ExceptionHandlingMiddleware`
(ver [ADR-0006](adr-0006-contratos-de-api.md)).

## Consequências

- **Positivas:** repetição de clique, retry de rede e duplo submit deixam de gerar dado
  duplicado; conflitos de edição viram feedback tratável no frontend em vez de
  sobrescrita silenciosa.
- **Custo aceito:** cada fluxo de lifecycle precisa de um teste de repetição. É explícito
  no backlog e vale o custo.
- **Risco controlado:** `rowVersion` opcional preserva clientes atuais; endurecer é uma
  decisão futura com janela declarada.

## Não é escopo

- Outbox pattern / entrega transacional de mensagens.
- Sagas ou compensação distribuída.
- Locks pessimistas de aplicação.
