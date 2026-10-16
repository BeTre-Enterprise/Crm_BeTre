# Playbook de migrations — expand / backfill / validate / contract

Guia reutilizável para **toda** migration estrutural da evolução do CRM. Vale junto com a
[ADR-0008](../architecture/adr-0008-evolucao-de-dados-e-preservacao-de-producao.md), que
define a decisão, e com o [mapa de compatibilidade](compatibility-map.md), que define o
destino de cada dado.

A premissa que governa tudo: **o banco de produção tem dados comerciais reais**. Nenhum
passo aqui pode depender de recriar o banco, e nenhuma migration é considerada pronta sem
reconciliação mensurável.

---

## 1. As quatro fases

| Fase | O que faz | Pode ir sozinha para `main`? |
| --- | --- | --- |
| **Expand** | Adiciona estrutura nova: coluna nullable, tabela, índice não único | Sim — é aditiva e reversível na prática |
| **Backfill** | Popula o novo a partir do legado, de forma idempotente | Sim |
| **Validate** | Reconcilia contagens, somas, FKs, nulos e documentos | Sim (é teste, não schema) |
| **Contract** | Torna obrigatório, cria unique, remove legado | **Só depois** das três anteriores estarem em produção |

Quando há dados reais envolvidos, **Expand e Contract não vão no mesmo PR**.

---

## 2. Checklist de uma migration estrutural

Antes de escrever a migration:

- [ ] O destino de cada coluna afetada está no [mapa de compatibilidade](compatibility-map.md).
- [ ] O [inventário](schema-inventory.md) está atualizado (o teste `SchemaInventoryTests` cobra isso).
- [ ] Está claro qual fase (E/B/V/C) esta migration representa.

Ao escrever:

- [ ] Nome segue o padrão do repositório: `CRM0NN_AssuntoEmPascalCase`.
- [ ] Coluna nova obrigatória em tabela existente **nasce nullable** (exceção: `rowversion`, preenchida pelo SQL Server).
- [ ] Nenhum `DropColumn`/`DropTable`/`RenameColumn`/`RenameTable` em `Up()` sem declarar Contract.
- [ ] Rename com dados **nunca** vira `DropColumn` + `AddColumn`.
- [ ] Unique constraint sobre tabela existente só entra depois de medir colisões reais.
- [ ] Backfill em `migrationBuilder.Sql(...)` é **idempotente**: rodar duas vezes dá o mesmo resultado.
- [ ] Backfill não usa `DELETE` sem `WHERE`, `TRUNCATE`, `DROP DATABASE` ou `DROP SCHEMA`.
- [ ] O SQL gerado foi lido — não apenas o C# da migration (`dotnet ef migrations script`).
- [ ] DDL que bloqueia tabela grande foi considerado (índice, alteração de tipo, constraint).

Depois de escrever:

- [ ] Existe teste de upgrade partindo de fixture legada (seção 5).
- [ ] A reconciliação está expressa como assert, não como comentário.
- [ ] O PR declara o que foi adicionado, o que foi backfilled e o que **não** foi removido.

---

## 3. Comandos

Gerar a migration (a partir da raiz do repositório):

```bash
dotnet ef migrations add CRM0NN_Assunto \
  --project src/BeTre.Leads.Infrastructure \
  --startup-project src/BeTre.Leads.Web
```

Ler o SQL que ela realmente produz, **sem tocar em banco nenhum**:

```bash
dotnet ef migrations script --idempotent \
  --project src/BeTre.Leads.Infrastructure \
  --startup-project src/BeTre.Leads.Web \
  --output artifacts/migrations/CRM0NN.sql
```

O startup project exige as variáveis mínimas de configuração
(`JWT_SECRET`, `CAPTCHA_BYPASS=true`, `ConnectionStrings__Default`). A connection string
não precisa apontar para um banco acessível para gerar script — o design time não conecta.

---

## 4. Guardrails automáticos

`tests/BeTre.Leads.Tests/Migrations/MigrationGuardrailTests.cs` inspeciona as operações
reais de cada migration (sem banco) e falha quando:

| Regra | Escopo |
| --- | --- |
| `DropColumn` / `DropTable` / `RenameColumn` / `RenameTable` em `Up()` | migrations novas, salvo Contract declarado |
| Coluna `NOT NULL` sem default em tabela pré-existente | migrations novas |
| Unique index sobre tabela pré-existente | migrations novas, salvo Contract declarado |
| SQL com `DROP DATABASE`, `TRUNCATE TABLE`, `DROP SCHEMA` ou `DELETE FROM` sem `WHERE` | **todas** as migrations |
| `EnsureDeleted` / `EnsureCreated` em qualquer arquivo de `src/` | todo o código de produção |

Migrations anteriores a `CRM033_OpportunityCommercialTimeline` são o **baseline legado**:
já estão aplicadas em produção e são imutáveis, então os guardrails de estrutura valem para
o que vier depois delas. As regras de SQL destrutivo valem para todas, sem exceção.

### Declarando um passo Contract

Quando uma migration legitimamente precisa remover ou renomear estrutura, ou criar unique
constraint sobre tabela com dados, registre-a em `DeclaredContractMigrations`, no próprio
arquivo de teste, com a justificativa e a Issue que autoriza:

```csharp
private static readonly IReadOnlyDictionary<string, string> DeclaredContractMigrations =
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["20260901120000_CRM040_RemoveLegacySource"] =
            "Issue #27: remove Leads.Source apos backfill de SourceId validado em producao.",
    };
```

A declaração é deliberadamente incômoda: ela força a decisão a aparecer no diff.

---

## 5. Testes de migration com dados reais

`SqlServerMigrationHarness` cria um banco SQL Server **descartável**, aplica migrations até
qualquer ponto do histórico, permite semear dados legados e depois aplicar o restante.

```csharp
await using var harness = SqlServerMigrationHarness.TryCreate("minhaissue");
if (harness is null) { SqlServerMigrationHarness.AssertSkipIsAllowed(); return; }

await harness.MigrateToAsync("20260625170337_CRM033_OpportunityCommercialTimeline");
await harness.ExecuteAsync(fixtureLegadaSql);

var totalAntes = await harness.ScalarAsync<decimal>("SELECT SUM(Total) FROM crm.Proposals");

await harness.MigrateToAsync();               // aplica a migration nova

await MigrationReconciliation.AssertSumAsync(
    harness, "crm.Proposals", "Total", totalAntes, "Total historico nao pode mudar.");
```

Asserts disponíveis em `MigrationReconciliation`: `AssertRowCountAsync`, `AssertSumAsync`,
`AssertNoNullsAsync`, `AssertNoOrphansAsync`, `AssertBackfillAsync`.

**Reconcilie contra a fotografia do estado anterior, não contra números fixos.** Um teste
com contagem hardcoded acaba medindo a fixture; um teste que compara antes e depois mede a
migration.

### Como habilitar

```bash
docker run -d --name mssql-dev \
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<senha-local>' -e MSSQL_PID=Developer \
  -p 11433:1433 mcr.microsoft.com/mssql/server:2022-latest

export MIGRATION_TESTS_SQLSERVER="Server=127.0.0.1,11433;User Id=sa;Password=<senha-local>;TrustServerCertificate=True;Encrypt=False"
export MIGRATION_TESTS_REQUIRED=true

dotnet test tests/BeTre.Leads.Tests/BeTre.Leads.Tests.csproj -c Release
```

Sem `MIGRATION_TESTS_SQLSERVER`, os testes de migration encerram sem asserts — o xunit 2.x
não permite pular em tempo de execução. `MIGRATION_TESTS_REQUIRED=true` transforma essa
ausência em falha, para que um pipeline que **deveria** cobrir migration não passe em
silêncio.

> A instância apontada por `MIGRATION_TESTS_SQLSERVER` é sempre descartável: o harness cria
> e derruba bancos por conta própria. **Nunca** aponte para produção.

### O exemplo real que já existe

`LegacyUpgradeTests` prova o caminho completo com o histórico deste repositório: aplica até
`CRM023`, semeia empresas, oportunidades, propostas e estimativas com valores comerciais
(e etapas com `SortOrder` duplicado, como acontece em base real), aplica todo o restante e
reconcilia:

- contagem preservada nas 5 tabelas;
- `SUM(ExpectedValue)`, `SUM(Proposals.Total)` e `SUM(Estimates.TotalPrice)` inalterados;
- backfill de `CRM024` aplicado a **todas** as linhas legadas (`GrossPrice`/`FinalPrice`/`TotalCost`);
- `RevenueRecurrence` e `Currency`, introduzidas depois, sem nulos;
- nenhuma FK órfã;
- `CRM030` renumerando `SortOrder` para `1..N` sem duplicata e **sem perder etapa**;
- do zero, o modelo do `LeadsDbContext` não diverge do snapshot de migrations.

---

## 6. Valores legados inválidos

Quando o backfill encontra dado que não se encaixa no destino:

1. **Nunca descarte.** A linha existe porque alguém a criou em uma negociação real.
2. **Nunca invente.** Não preencha com um default plausível que pareça dado verdadeiro
   (um `CommercialSource` chamado "Desconhecido" é dado inventado).
3. Deixe nulo e **meça**: quantas linhas ficaram sem destino, e registre o número no PR.
4. Se a coluna precisa virar obrigatória, o Contract só acontece depois de o negócio
   resolver essas linhas — por processo, não por `UPDATE`.

## 7. Defaults temporários

Um default só é aceitável quando representa a verdade para as linhas existentes
(`IsDeleted = 0`, `IsActive = 1`). Default de conveniência para permitir `NOT NULL`
(`Status = 'Desconhecido'`, `Amount = 0`) esconde dado ausente e é proibido: nesse caso a
coluna nasce nullable.

## 8. FKs e unique constraints

- FK nova nasce **nullable** e sem `Cascade` até que o backfill esteja validado.
- `Cascade` só é escolhido quando apagar o pai realmente deve apagar o filho. Para
  histórico comercial, o padrão é `Restrict` ou `SetNull`.
- Unique constraint segue a ordem da seção 3 do [mapa de compatibilidade](compatibility-map.md):
  coluna → backfill → **medir colisões** → resolver por processo → constraint.

## 9. Rollback vs. forward-fix

`Down()` é implementado quando é tecnicamente seguro, e serve para desenvolvimento local e
para os testes de upgrade. **A estratégia de produção é forward-fix:** problema detectado
depois da migration é corrigido por uma migration nova.

Rollback real só é opção enquanto nenhuma escrita nova ocorreu, e depende de backup —
nunca do `Down()`, que não restaura dado que a migration transformou.

## 10. O que nunca entra em uma migration

- `EnsureDeleted`, `EnsureCreated` ou recriação de banco.
- Seed que sobrescreve ou apaga dado existente. Seed de dado de referência é aceitável
  apenas quando é idempotente e não colide com o que o cliente já configurou.
- `DELETE` em massa sem `WHERE`.
- Dependência de o banco estar vazio.
- Qualquer execução contra a VPS: o escopo deste programa termina em código, migration e
  teste local. O cutover é uma rodada separada
  ([ADR-0008](../architecture/adr-0008-evolucao-de-dados-e-preservacao-de-producao.md), seção 8).
