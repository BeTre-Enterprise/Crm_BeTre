# ADR-0010 — Seams que reduzem o custo de um SaaS futuro

- **Status:** Aceita
- **Epic:** E01 (define), E15 (aprofunda)
- **Issue:** Leads_API#16 (detalhado em Leads_API#79 e #80)

## Contexto

Existe intenção de, no futuro, oferecer o CRM para mais de uma organização. Implementar
multi-tenancy agora custaria caro, atrasaria todo o backlog comercial e introduziria risco
em um sistema com dados reais de um único cliente.

Ao mesmo tempo, decisões tomadas agora sem nenhum cuidado tornam a transição futura muito
mais cara — especialmente ownership de dados, storage, configuração e branding.

## Decisão

### 1. O CRM continua single-organization nesta fase

**Não** implementamos agora: coluna de tenant, filtro global de tenant, provisionamento,
billing, plano/assinatura, administração multi-organização, marketplace ou onboarding
self-service.

### 2. Preservamos seams baratos, não abstrações caras

O critério para aceitar um seam é: **custo próximo de zero hoje, economia significativa
depois**. Seams aceitos:

| Seam | Como se manifesta hoje | O que economiza depois |
| --- | --- | --- |
| **Identidade de dados por chave própria** | Toda entidade tem `Guid` próprio, nunca chave natural compartilhada | Migração e merge de bases sem colisão de PK |
| **Storage atrás de porta** | `IAttachmentFileStorage` (ADR-0005) | Particionar arquivos por organização sem tocar em negócio |
| **Configuração resolvida na composition root** | Nada lê `IConfiguration` fora da `Infrastructure`/`Web` | Configuração por tenant vira uma resolução, não uma refatoração |
| **Branding em um único ponto** | `Web/Common/Branding` e tokens do Design System no frontend | Trocar identidade visual sem caçar literais |
| **Contexto do requisitante explícito** | Serviços recebem `userId`/escopo como parâmetro, não leem `HttpContext` | Acrescentar `organizationId` ao contexto é aditivo |
| **Jobs idempotentes** | Scheduler de relacionamento reprocessável (ADR-0003) | Particionar execução por organização |
| **Ownership de dados modelado** | `OwnerUserId` explícito nos agregados comerciais | Base para escopo por organização |

### 3. A regra que realmente importa: contexto explícito

Nenhum serviço de `Application` lê o usuário atual de um estado ambiente
(`HttpContext.User`, `AsyncLocal`, singleton estático). Quem chama passa o contexto.

Essa é a decisão de maior impacto: com contexto explícito, acrescentar organização ao
escopo no futuro é um parâmetro a mais em assinaturas já existentes. Com contexto
implícito, é uma varredura em todo o código.

### 4. Nada nasce com dependência de "instância única"

Evitamos: caches estáticos de dados de negócio, singletons com estado mutável de domínio,
caminhos de arquivo fixos fora do storage, e configuração de negócio hardcoded em constante.

### 5. O que fica explicitamente adiado

Modelo de tenancy (schema por tenant vs. coluna discriminadora vs. banco por tenant),
estratégia de migração single→multi, isolamento de storage e política de cache por tenant
ficam adiados. Esta ADR não escolhe entre eles; garante que a escolha continue possível.
Continua valendo que **nada disso está implementado**.

## Consequências

- **Positivas:** nenhum custo relevante hoje; a porta para SaaS permanece aberta.
- **Custo aceito:** passar contexto explicitamente é levemente mais verboso do que ler um
  ambiente.
- **Risco controlado:** ao não implementar tenancy agora, evitamos introduzir filtro global
  não testado em um banco com dados reais.

## Não é escopo

- Qualquer implementação de multi-tenancy.
- Billing, planos, provisionamento.
- Plataforma administrativa enterprise.
