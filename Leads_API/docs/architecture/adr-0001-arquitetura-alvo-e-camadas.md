# ADR-0001 — Arquitetura alvo e regras de dependência entre camadas

- **Status:** Aceita
- **Epic:** E01 — Fundação de evolução e segurança de migração
- **Issue:** Leads_API#16

## Contexto

A solução já está organizada em quatro projetos (`BeTre.Leads.Domain`,
`BeTre.Leads.Application`, `BeTre.Leads.Infrastructure`, `BeTre.Leads.Web`). Hoje
`Domain` não referencia nenhum pacote NuGet, o que é uma propriedade valiosa e frágil:
basta um `using Microsoft.EntityFrameworkCore` conveniente para perdê-la.

A evolução do CRM vai tocar domínio, dados e UX em ~112 Issues executadas
incrementalmente. Sem uma regra de dependência explícita e verificável, cada Issue tende a
resolver o acoplamento do jeito mais rápido no momento, e o resultado agregado é uma
arquitetura sem forma.

## Decisão

### 1. Modular monolith, quatro camadas, sem reescrita

Mantemos o monolito modular. **Não** migramos para microservices, CQRS generalizado nem
event sourcing durante este programa.

| Camada | Responsabilidade | Pode referenciar |
| --- | --- | --- |
| `Domain` | Entidades, agregados, value objects, enums de domínio, invariantes e cálculos puros. Sem I/O. | **Nada.** Nem projetos, nem pacotes NuGet. |
| `Application` | Serviços de módulo, use cases, DTOs, validação, **portas** (interfaces) para persistência e providers externos. | `Domain` + `FluentValidation`, `Polly`, `Microsoft.Extensions.Logging.Abstractions`. |
| `Infrastructure` | Implementação das portas: EF Core / SQL Server, storage de arquivos, e-mail, captcha, hashing, JWT, telemetria. | `Domain`, `Application` e os pacotes de infraestrutura. |
| `Web` | Composition root: controllers, middlewares, filtros, autenticação/autorização, Swagger, health. | `Application`, `Infrastructure`, `Domain`. |

### 2. Dependências proibidas (regras duras)

Estas regras são verificadas por teste automatizado. Quebrá-las quebra o build:

- `Domain` **não pode** referenciar `Application`, `Infrastructure`, `Web` nem qualquer
  pacote externo — inclusive `Microsoft.EntityFrameworkCore*`, `FluentValidation`,
  `Microsoft.AspNetCore.*`, `System.Text.Json` como dependência de contrato de domínio,
  MailKit, Serilog e OpenTelemetry.
- `Application` **não pode** referenciar `Infrastructure` nem `Web`, e não pode depender de
  `Microsoft.EntityFrameworkCore*` nem de `Microsoft.AspNetCore.*`.
  Consequência prática: `IQueryable` **não** faz parte da assinatura de uma porta; portas
  devolvem DTOs, agregados ou `PagedResult<T>` já materializados.
- `Infrastructure` **não pode** referenciar `Web`.
- `Web` **não pode** conter regra de negócio. Controller que decide preço, transição de
  estágio ou elegibilidade de conversão está no lugar errado.

### 3. Dependências permitidas e onde o EF Core vive

`LeadsDbContext`, as `IEntityTypeConfiguration<T>` e as migrations vivem **exclusivamente**
em `BeTre.Leads.Infrastructure/Persistence`. Nenhum atributo de mapeamento
(`[Table]`, `[Column]`, `[Key]`) é usado nas entidades de `Domain`: o mapeamento é sempre
por Fluent API, para que o domínio permaneça agnóstico de persistência.

`Application` conhece persistência apenas por três formas:

- `IUnitOfWork` (`Application/Common/Persistence`) para confirmar a unidade de trabalho;
- interfaces de repositório por módulo (`Application/Modules/<Módulo>/Interfaces`);
- contratos de leitura (read models) declarados como DTO no próprio módulo.

### 4. Web → Application: uma porta de entrada por operação

Cada endpoint chama **um** método de serviço da `Application`. Um controller não compõe
duas chamadas de serviço para formar uma operação transacional — se a operação é única do
ponto de vista do negócio, ela é um método único na `Application`, com uma transação única
(ver [ADR-0003](adr-0003-transacoes-e-consistencia.md)).

O controller é responsável apenas por: autorização declarativa, binding/validação de
`ModelState`, tradução HTTP ⇄ DTO, e escolha do status code
(ver [ADR-0006](adr-0006-contratos-de-api.md)).

### 5. Organização interna por módulo, não por tipo técnico

Dentro de `Application` e `Infrastructure`, o eixo primário de organização é o **módulo de
negócio** (`Modules/Leads`, `Modules/Opportunities`, `Modules/Proposals`, …), e o eixo
secundário é o tipo técnico (`Dtos`, `Interfaces`, `Repositories`, `Validators`).
Novas funcionalidades seguem esse eixo; não criamos pastas globais `Services/`,
`Helpers/` ou `Managers/` fora de um módulo.

`Domain` é organizado por agregado (`Leads/`, `Opportunities/`, `Proposals/`, …), com
`Domain/Shared` reservado a value objects e exceções realmente transversais.

### 6. Onde ficam decisões que atravessam módulos

Comportamento transversal fica em `Application/Common` (contratos de paginação,
concorrência, erros) ou em middleware da `Web`. Não duplicamos essas estruturas por
módulo: se dois módulos precisam do mesmo shape de erro ou paginação, o shape é único.

## Consequências

- **Positivas:** o domínio continua testável sem banco; portas explícitas permitem que
  Issues de frontend avancem contra contratos estáveis; a regra é verificável e não
  depende de revisão humana.
- **Custo aceito:** algumas consultas ficam mais verbosas por não vazar `IQueryable` para
  a `Application`. É o preço de manter a fronteira real.
- **Risco controlado:** o teste de arquitetura falha ruidosamente quando alguém adiciona um
  `PackageReference` no `Domain`, mesmo que o build normal continue verde.

## Não é escopo

- Extrair módulos para assemblies separados.
- Introduzir mediator/pipeline behaviors genéricos.
- Substituir EF Core por outro ORM ou por SQL manual generalizado.
- Criar uma camada de "Application.Abstractions" separada apenas por simetria.
