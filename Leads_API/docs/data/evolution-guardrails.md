# Guardrails de evolução segura — backup, ensaio e reconciliação

O CRM tem dados comerciais reais em produção: leads convertidos, empresas, contatos,
oportunidades, atividades, estimativas, propostas, PDFs e anexos de clientes. Este
documento define as regras **não negociáveis** que qualquer mudança de schema ou deploy
precisa respeitar.

Ele é o par operacional da
[ADR-0008](../architecture/adr-0008-evolucao-de-dados-e-preservacao-de-producao.md) (decisão)
e do [playbook de migrations](migration-playbook.md) (como escrever a migration).

**Escopo deste documento:** o que vale desde agora, para toda a evolução funcional.
O runbook de cutover — janela de manutenção, comandos finais da VPS, checklist de smoke e
rollout — só é fechado quando existir uma release candidata aprovada, em `Leads_API#82`.
A seção 8 lista explicitamente o que fica para lá.

---

## 1. Os cinco guardrails que bloqueiam uma mudança de schema

Uma mudança de schema **não pode ser mergeada** enquanto qualquer um destes for falso:

| # | Guardrail | Como é verificado |
| --- | --- | --- |
| **G1** | Nenhum caminho do sistema recria, reseta ou apaga o banco | `MigrationGuardrailTests` proíbe `EnsureDeleted`/`EnsureCreated` em `src/` e SQL destrutivo em qualquer migration |
| **G2** | A migration segue expand/backfill/validate/contract | `MigrationGuardrailTests` bloqueia remoção/rename e coluna obrigatória sem default em tabela existente |
| **G3** | Existe critério **mensurável** de reconciliação para a mudança | Assert em teste de upgrade (`MigrationReconciliation`), não comentário no PR |
| **G4** | Anexos e documentos entram no plano de preservação | Reconciliação inclui `AttachmentMetadata` e a resolubilidade do `StorageKey` |
| **G5** | O upgrade foi ensaiado contra dados representativos | `LegacyUpgradeTests` ou teste equivalente da própria Issue |

Os três primeiros são verificados automaticamente pela suíte. G4 e G5 dependem da Issue
declarar o que precisa sobreviver — o [mapa de compatibilidade](compatibility-map.md) já
traz isso por transformação.

---

## 2. Backup: o que precisa existir antes de qualquer migration em produção

Backup **não é só o `.bak` do SQL Server.** Restaurar apenas o banco deixa o sistema
inconsistente, porque metadados de anexo passariam a apontar para arquivos que o rollback
não trouxe de volta.

O conjunto mínimo, todos do **mesmo instante lógico**:

| Item | Onde vive hoje | Por que é obrigatório |
| --- | --- | --- |
| **Banco** | `/var/backups/betre/database/*.bak` | Estado comercial completo |
| **Anexos e PDFs** | diretório de `Attachments:RootPath` | O banco só guarda `StorageKey`; o binário vive fora ([ADR-0005](../architecture/adr-0005-arquivos-e-documentos.md)) |
| **Artefato da aplicação** | `/var/backups/betre/leadsapi/*.tar.gz` | Rollback de binário sem rebuild |
| **Nomes das variáveis de ambiente** | inventário por nome, **nunca** valores | Recriar o serviço sem vazar segredo |

A convenção de nome já usada em produção — `BeTreLeads-before-<MIGRATION>-<timestamp>.bak` —
é mantida: ela amarra o backup à migration que ele precede.

**Regras:**

- Backup de banco e de anexos são feitos na mesma janela, sem escrita entre eles.
- Um backup só conta como válido depois de **restaurado com sucesso** em ambiente isolado
  (seção 3). Backup nunca testado é esperança, não garantia.
- Segredos nunca entram em backup versionado nem são impressos em log de deploy.

---

## 3. Restauração de ensaio

Toda migration estrutural é ensaiada contra uma **cópia restaurada**, em ambiente isolado,
antes de qualquer execução em produção.

```
backup de produção  →  restore em instância isolada  →  snapshot de contagens/somas (antes)
                                                     →  migration (dry-run)
                                                     →  snapshot de contagens/somas (depois)
                                                     →  checagens de integridade referencial
                                                     →  comparar antes × depois
```

Requisitos do ambiente de ensaio:

- **Isolado.** Sem rota de rede para produção, sem SMTP real, sem credenciais de produção.
- **Descartável.** Recriado a cada ensaio, para que o resultado seja reproduzível.
- **Anexos incluídos.** Restaurar só o banco valida metade do problema.

Nenhum ensaio acontece na VPS de produção. "Só para testar rapidinho" é exatamente o
cenário que este documento existe para impedir.

---

## 4. Dry-run da migration

O SQL que será executado é **lido antes de rodar**, nunca inferido do C#:

```bash
dotnet ef migrations script --idempotent \
  --project src/BeTre.Leads.Infrastructure \
  --startup-project src/BeTre.Leads.Web \
  --output artifacts/migrations/<migration>.sql
```

O script idempotente é gerado offline (não conecta em banco) e revisado procurando:

- `DROP`, `TRUNCATE`, `DELETE` sem `WHERE`;
- `ALTER COLUMN` que estreite tipo ou tamanho;
- criação de índice ou constraint em tabela grande, pelo custo de lock;
- backfill que não seja idempotente.

Depois, o mesmo script é aplicado à cópia restaurada e o tempo de execução é medido — é ele
que dimensiona a janela, não uma estimativa.

---

## 5. Checks de pré e pós migration

### Pré

1. Backup de banco **e** anexos concluído e restaurado com sucesso no ensaio.
2. Snapshot de contagens/somas comerciais na cópia; resultado guardado.
3. Script da migration revisado (seção 4).
4. Suíte de testes verde, incluindo os testes de migration com SQL Server.
5. Espaço em disco suficiente para o backup e para o crescimento previsto.

### Pós

1. Snapshot de contagens/somas executado de novo; **comparado com o anterior**.
2. Checagens de integridade referencial sem órfãos entre agregados comerciais.
3. Anexos: para cada `AttachmentMetadata` com `StorageKey`, o arquivo existe no storage.
4. `GET /health/live` e `GET /health/ready` respondendo `Healthy`.
5. Histórico de migration (`dbo.__EFMigrationsHistory`) contendo a migration esperada.

---

## 6. Critérios mensuráveis de reconciliação

Um resultado só é aceito quando **todos** batem:

| Critério | Regra |
| --- | --- |
| **Contagem** | Linhas por tabela idênticas antes e depois, ou a diferença é o efeito declarado da migration |
| **Soma comercial** | `SUM(ExpectedValue)`, `SUM(Proposals.FinalPrice)`, `SUM(Estimates.TotalPrice)`, `SUM(TotalHours)` inalterados |
| **Distribuição de status** | Nenhum registro muda de status sem que isso seja o objetivo da migration |
| **Integridade referencial** | Sem órfãos entre agregados comerciais (Company, Opportunity, Proposal, etc.) |
| **Rastro de conversão** | Contagem de leads com `ConvertedCompanyId`/`ConvertedContactId`/`ConvertedOpportunityId` preservada |
| **Documentos** | Contagem de anexos por `EntityType` preservada, nenhum anexo sem `StorageKey` nem referência externa, e todo `StorageKey` resolvível no storage |
| **Nulos** | Zero nulos em coluna que a migration torna obrigatória |
| **Idempotência** | Reexecutar o backfill não altera o resultado |

Contagem igual com soma diferente é o pior tipo de regressão: nada quebra, e o valor
comercial some em silêncio. Por isso a soma é critério separado da contagem.

---

## 7. Abortar, rollback e forward-fix

### Quando abortar imediatamente

- Integridade referencial encontra órfãos entre agregados comerciais.
- Contagem ou soma comercial diverge sem explicação.
- Anexo referenciado não é encontrado no storage.
- Migration excede em muito o tempo medido no ensaio (indica dado ou plano diferente do previsto).
- `/health/ready` não volta a `Healthy`.

Abortar significa **parar antes de liberar escrita** para os usuários. Um sistema com
schema novo e dados inconsistentes recebendo escrita transforma um problema reversível em
irreversível.

### Rollback vs. forward-fix

| Situação | Estratégia |
| --- | --- |
| Falha detectada **antes** de liberar escrita | Rollback: restaurar banco + anexos + artefato anterior |
| Falha detectada **depois** de escrita nova | **Forward-fix**: nova migration corretiva |

`Down()` **não** é o mecanismo de rollback em produção: ele não restaura dado que a
migration transformou. Rollback real é restauração de backup, e só é possível enquanto
nenhuma escrita nova ocorreu.

Por isso o artefato anterior da aplicação e o backup precisam continuar disponíveis durante
toda a janela em que um rollback ainda faz sentido.

---

## 8. O que **não** está fechado aqui

Estas decisões dependem de existir uma release candidata e são fechadas em `Leads_API#82`:

- janela de manutenção real (data, horário, duração aceitável);
- comandos específicos da VPS e sequência exata de parada/subida do serviço;
- checklist de smoke funcional pós-deploy e critério de aceite da release;
- plano de comunicação com os usuários;
- quem executa e quem autoriza o cutover.

Até lá, **nada é executado em produção**. O escopo do programa de evolução termina em
código, migrations, testes e merges. `Leads_API#82` fecha o runbook — e nem ela, por si só,
autoriza deploy.

---

## 9. Proibições permanentes

Independem de release, janela ou autorização:

- Resetar, recriar ou apagar o banco de produção.
- `EnsureDeleted`/`EnsureCreated` em qualquer caminho de produção.
- Executar migration diretamente na VPS fora do runbook aprovado.
- Rodar script destrutivo ou seed em produção.
- Acessar produção para "testar rapidinho".
- Alterar dados reais fora de um processo de negócio.
- Apagar anexos ou PDFs históricos.
- Apontar `MIGRATION_TESTS_SQLSERVER` para produção — o harness de teste **cria e derruba
  bancos** por conta própria.
- Assumir, em qualquer código ou documento, que o banco está vazio.
