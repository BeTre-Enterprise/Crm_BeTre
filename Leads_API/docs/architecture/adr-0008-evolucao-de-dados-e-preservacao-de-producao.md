# ADR-0008 — Evolução de schema e preservação dos dados reais

- **Status:** Aceita
- **Epic:** E01 (define), E04 / E07 / E10 (consomem)
- **Issue:** Leads_API#16 (operacionalizado em Leads_API#17, #18 e #20)

## Contexto

O CRM está em produção com dados comerciais reais: leads convertidos, empresas, contatos,
oportunidades, atividades, estimativas, propostas, PDFs e anexos de clientes. A evolução
planejada remodela recorrência de oportunidade, propostas versionadas, timeline,
referências comerciais e identidade normalizada — ou seja, mexe justamente onde há
histórico que não pode ser perdido.

Esta ADR fixa a decisão arquitetural. O procedimento detalhado vive em
`Leads_API#18` (padrão de migration) e `Leads_API#20` (guardrails de backup e
reconciliação).

## Decisão

### 1. Nenhum caminho do sistema assume banco vazio

É **proibido**, em qualquer código, script, teste ou documentação de produção:

- `EnsureDeleted`, `EnsureCreated` como estratégia de schema, ou recriação do banco;
- seed que apaga ou sobrescreve dados existentes;
- migration que dependa de tabela vazia para funcionar;
- fixture de desenvolvimento aplicada a um ambiente com dados reais.

Testes usam provider in-memory ou banco descartável próprio; isso é uma decisão de teste e
nunca vira caminho de produção.

### 2. Expand → Backfill → Validate → Contract

Toda mudança estrutural com dados existentes é decomposta em quatro passos, **em
migrations/Issues separadas quando houver risco**:

1. **Expand** — adicionar o novo (coluna nullable, nova tabela, novo índice não único).
   O schema antigo continua funcionando. Deploy seguro sozinho.
2. **Backfill** — popular o novo a partir do antigo, de forma idempotente e re-executável.
3. **Validate** — reconciliar: contagens, somas de valores comerciais, integridade
   referencial, ausência de nulos onde o novo passará a ser obrigatório.
4. **Contract** — só então tornar obrigatório, criar unique constraint e remover o legado.

O passo 4 nunca acontece no mesmo PR do passo 1 quando há dados reais envolvidos.

### 3. Operações destrutivas exigem justificativa explícita

`DropColumn`, `DropTable`, `RenameColumn` e `RenameTable` sobre estrutura com dados são
tratadas como **Contract**, e só são aceitas quando:

- o backfill correspondente já está em produção há pelo menos uma release;
- existe critério de reconciliação registrado e verificado;
- o PR declara explicitamente o que está sendo removido e por quê.

Rename de coluna com dados **nunca** é implementado como `DropColumn` + `AddColumn`.

### 4. Colunas novas obrigatórias nascem nullable

Adicionar uma coluna `NOT NULL` a uma tabela com linhas exige default — e default de
conveniência esconde dado ausente. A regra é: nasce nullable, é preenchida por backfill,
e só vira obrigatória no Contract, quando a reconciliação provar que não há nulos.

### 5. Unique constraints entram depois da limpeza

Uma constraint de unicidade nova (por exemplo, identidade normalizada para deduplicação —
`Leads_API#30`) só é criada depois de:

1. calcular a chave normalizada em coluna nova;
2. medir quantas colisões existem hoje nos dados reais;
3. resolver as colisões por processo de negócio (merge/dedupe), não por descarte.

Até lá, a unicidade é validada em aplicação e monitorada, não imposta pelo banco.

### 6. Migrations são forward-fix por padrão

`Down` é implementado quando é tecnicamente seguro, mas a estratégia operacional de
produção é **forward-fix**: um problema detectado após a migration é corrigido por uma
nova migration, não por rollback de schema com dados novos já gravados. Rollback fica
restrito à janela em que nenhuma escrita nova ocorreu, e depende de backup — nunca do
`Down`.

### 7. Reconciliação é parte da definição de pronto

Uma Issue que muda schema só está pronta com critérios **mensuráveis**: quantas linhas
esperadas, quais somas devem bater, quais FKs não podem ficar órfãs, quais documentos
precisam continuar acessíveis. "Rodou sem erro" não é reconciliação.

Documentos e anexos entram no plano de preservação junto com as tabelas
(ver [ADR-0005](adr-0005-arquivos-e-documentos.md)).

### 8. Nada é executado em produção durante a evolução

O escopo deste programa termina em código, migrations, testes e merges. Nenhuma migration é
aplicada na VPS, nenhum script roda contra o banco real, nenhum deploy é executado. O
cutover é uma rodada separada, coberta por `Leads_API#82`, e nem essa Issue autoriza deploy
por si só.

## Consequências

- **Positivas:** o histórico comercial sobrevive à remodelagem; cada mudança estrutural é
  auditável e reversível por forward-fix.
- **Custo aceito:** algumas mudanças ocupam duas ou três Issues em vez de uma, e o schema
  carrega estrutura legada temporária.
- **Risco controlado:** o padrão é verificável por teste de guardrail sobre as operações de
  migration (`Leads_API#18`), não apenas por disciplina.

## Não é escopo

- Executar backup/restore reais.
- Definir janela de manutenção.
- Zero-downtime deployment.
