# Arquitetura do CRM BeTre — índice de ADRs

Este diretório contém as decisões de arquitetura (ADRs) que orientam o programa de evolução
do CRM BeTre. As ADRs são **normativas**: qualquer Issue do backlog deve ser implementada
dentro delas ou registrar explicitamente, na própria Issue/PR, por que uma decisão precisou
ser revista.

O objetivo é **pragmático**: preservar a separação atual (`Domain` / `Application` /
`Infrastructure` / `Web`) onde ela é saudável, tornar as fronteiras de módulo explícitas e
evitar que a evolução introduza padrões concorrentes.

## Princípios que valem para todas as ADRs

1. **O banco de produção tem dados reais.** Nenhuma decisão pode assumir banco vazio,
   `EnsureDeleted`, recriação de schema ou seed destrutivo. Ver [ADR-0008](adr-0008-evolucao-de-dados-e-preservacao-de-producao.md).
2. **Evolução incremental.** Cada Issue precisa ser mergeável isoladamente em `main`,
   deixando o sistema funcional. Nenhuma ADR exige um "big bang" de refatoração.
3. **Sem reescrita cosmética.** Renomear ou mover código só é aceitável quando remove
   ambiguidade real ou é exigido pela Issue.
4. **Fora de escopo permanente do programa:** microservices, CQRS generalizado,
   event sourcing, message broker e multi-tenancy real em produção.

## Índice

| ADR | Assunto | Escopo principal |
| --- | --- | --- |
| [ADR-0001](adr-0001-arquitetura-alvo-e-camadas.md) | Arquitetura alvo e regras de dependência entre camadas | Todas as Epics |
| [ADR-0002](adr-0002-fronteiras-de-modulo.md) | Fronteiras dos módulos do CRM e comunicação entre eles | E04–E13 |
| [ADR-0003](adr-0003-transacoes-e-consistencia.md) | Transações, `UnitOfWork`, concorrência e idempotência | E05, E07, E09, E10 |
| [ADR-0004](adr-0004-timeline-e-auditlog.md) | Timeline comercial vs. AuditLog técnico e emissão de eventos | E03, E06, E13 |
| [ADR-0005](adr-0005-arquivos-e-documentos.md) | Anexos, PDFs e documentos comerciais | E03, E10 |
| [ADR-0006](adr-0006-contratos-de-api.md) | Contratos HTTP e cliente do frontend | E01, todas as Epics com API |
| [ADR-0007](adr-0007-providers-externos.md) | Providers externos, portas e adapters | E13 |
| [ADR-0008](adr-0008-evolucao-de-dados-e-preservacao-de-producao.md) | Evolução de schema e preservação dos dados reais | E01, E04, E07, E10 |
| [ADR-0009](adr-0009-quando-criar-cada-abstracao.md) | Quando criar use case, domain service, repository ou nada disso | Todas as Epics |
| [ADR-0010](adr-0010-seams-para-saas-futuro.md) | Seams que reduzem o custo de um SaaS futuro | E15 |
| [ADR-0011](adr-0011-lifecycle-comercial-de-empresa.md) | Estado comercial de Empresa é derivado, não declarado | E04 |

Além das ADRs, [`seams-de-plataforma.md`](seams-de-plataforma.md) mapeia quem é dono de cada configuração.

## Fluxo de uma requisição

```
HTTP  →  Web (Controller)
             │  autoriza, valida ModelState, traduz HTTP ⇄ DTO
             ▼
         Application (Service / UseCase)
             │  orquestra, valida regra de aplicação, abre a unidade de trabalho
             ├────────────► Domain (agregado, invariante, cálculo)
             │                    retorna estado válido ou lança DomainException
             └────────────► Infrastructure (repositório, provider externo)
                                  via interface declarada na Application
```

`Web` nunca fala com `Infrastructure` para regra de negócio; `Application` nunca conhece
tipos concretos de `Infrastructure`; `Domain` não conhece ninguém.

## Grafo de dependências permitido

```
                    ┌──────────────────────┐
                    │  BeTre.Leads.Web     │  Controllers, middlewares, filtros,
                    │  (composition root)  │  Swagger, autenticação
                    └───────┬──────┬───────┘
                            │      │
              ┌─────────────┘      └──────────────┐
              ▼                                   ▼
┌──────────────────────────┐        ┌───────────────────────────────┐
│ BeTre.Leads.Application  │◄───────│ BeTre.Leads.Infrastructure    │
│ serviços, DTOs, portas,  │        │ EF Core, SQL Server, e-mail,  │
│ validação, contratos     │        │ storage, captcha, JWT         │
└────────────┬─────────────┘        └───────────────┬───────────────┘
             │                                      │
             └──────────────┬───────────────────────┘
                            ▼
                ┌────────────────────────┐
                │  BeTre.Leads.Domain    │  entidades, agregados, VOs,
                │  (sem dependências)    │  invariantes, cálculos puros
                └────────────────────────┘
```

Seta = "pode referenciar". Não existem setas de volta.

A regra é verificada automaticamente por
`tests/BeTre.Leads.Tests/Architecture/LayerDependencyTests.cs`; violar uma dependência
quebra o build de testes, não apenas a documentação.

## Como adicionar uma ADR

1. Crie `adr-00NN-titulo-curto.md` seguindo o formato dos arquivos existentes
   (Contexto → Decisão → Consequências → Não é escopo).
2. Registre a ADR na tabela de índice acima.
3. ADRs não são reescritas: quando uma decisão muda, crie uma nova ADR e marque a anterior
   como **Substituída por ADR-00MM** no cabeçalho.
