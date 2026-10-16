# ADR-0009 — Quando criar use case, domain service, repository ou nada disso

- **Status:** Aceita
- **Epic:** E01 (define), todas as Epics
- **Issue:** Leads_API#16

## Contexto

O código atual mistura dois estilos legítimos: use cases explícitos
(`Application/UseCases/CreateLead`) e serviços por módulo
(`Application/Modules/<Módulo>/<X>Service`). Com ~112 Issues por implementar, a ausência de
uma regra faria cada Issue escolher por gosto — e o resultado seria as duas convenções
duplicadas em todo módulo.

## Decisão

### 1. Serviço de módulo é o padrão

A porta de entrada de uma operação é um método em `I<Módulo>Service`. É o que a maior parte
do código já faz e é o que novas Issues devem seguir.

Um serviço de módulo:

- expõe métodos que correspondem a **intenções de negócio** (`ConvertAsync`,
  `MoveToStageAsync`), não a operações de banco (`UpdateAsync` genérico);
- não conhece HTTP;
- é o dono do limite transacional (ver [ADR-0003](adr-0003-transacoes-e-consistencia.md)).

### 2. Use case dedicado: apenas para fluxos com colaboradores próprios

Cria-se uma classe de use case separada quando o fluxo tem **dependências que não
pertencem ao serviço do módulo** e arrastá-las para lá poluiria todos os outros métodos —
por exemplo, `CreateLead` público, que envolve captcha, consentimento LGPD, e-mail e
rate limiting.

Os use cases existentes permanecem. Não se converte serviço em use case (nem o contrário)
por consistência estética.

### 3. Domain service: só quando a regra não pertence a um agregado

A regra vai para o **agregado** por padrão. Um domain service (classe pura em `Domain`, sem
I/O — como `PricingCalculator` e `DuplicateNormalizer`) só é criado quando a regra:

- envolve mais de um agregado sem que nenhum seja dono natural; **ou**
- é um cálculo puro reutilizado por vários agregados/serviços.

Se a "regra" precisa consultar o banco, ela não é domain service — é orquestração na
`Application`.

### 4. Repository: um por agregado raiz, com métodos de intenção

- Um repositório por agregado raiz. Entidades filhas são acessadas pela raiz.
- Métodos expressam intenção (`GetForConversionAsync`, `SearchBoardAsync`), não
  `IQueryable` genérico. Nenhuma porta devolve `IQueryable`
  (ver [ADR-0001](adr-0001-arquitetura-alvo-e-camadas.md)).
- Repositório **não** chama `SaveChangesAsync`.
- Repositório **não** contém regra de negócio — filtro de autorização e de visibilidade
  são decididos pelo serviço e passados como parâmetro explícito.

Read models de leitura pesada (360º, board, dashboard) podem ter repositório próprio,
separado do repositório de escrita do agregado, projetando direto para DTO.

### 5. DTO: um por direção, sem reaproveitar entidade

Entidades de `Domain` nunca são serializadas para HTTP. Cada operação tem DTO de entrada e
de saída no módulo. Não se reaproveita um DTO de leitura como corpo de escrita "porque os
campos são quase os mesmos" — campos calculados e `rowVersion` tornam isso uma fonte
recorrente de bug.

### 6. Validação em duas camadas, com papéis distintos

| Camada | Responsabilidade | Ferramenta |
| --- | --- | --- |
| `Application` | Forma da entrada: obrigatoriedade, formato, tamanho, faixa | FluentValidation |
| `Domain` | Invariante do agregado: o que nunca pode ser verdade | `DomainException` no próprio agregado |

A validação de domínio **não** é substituída pela de entrada. Um agregado precisa recusar
estado inválido mesmo que alguém o construa por outro caminho.

### 7. Quando não criar nada

Não crie interface para algo que tem exatamente uma implementação, não é substituído em
teste e não atravessa camada. Não crie um "Manager", "Helper" ou "Facade" para agrupar
métodos sem coesão. Não crie uma camada de mapeamento genérica: mapeamento explícito é mais
longo e muito mais fácil de depurar.

## Consequências

- **Positivas:** as próximas Issues têm resposta pronta para "onde isso mora"; a revisão de
  PR discute negócio em vez de layout.
- **Custo aceito:** convivência entre use cases legados e serviços de módulo. É deliberada
  e documentada, não acidental.
- **Risco controlado:** o critério de "quando criar" é objetivo o bastante para ser
  aplicado sem discussão caso a caso.

## Não é escopo

- Migrar tudo para CQRS ou mediator.
- Introduzir AutoMapper ou equivalente.
- Uniformizar use cases e serviços em um único estilo.
