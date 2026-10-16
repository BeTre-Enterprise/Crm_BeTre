# ADR-0007 — Providers externos, portas e adapters

- **Status:** Aceita
- **Epic:** E01 (define), E13 (consome)
- **Issue:** Leads_API#16

## Contexto

Hoje o sistema fala com providers externos em três pontos: e-mail (MailKit/SMTP), captcha e
telemetria (OpenTelemetry). Templates e automações de relacionamento usam as mesmas portas
de entrega; canais futuros (WhatsApp, calendário) entram como adapters, não como módulos
de negócio novos.

O risco concreto é o domínio comercial passar a conhecer o vocabulário do provider —
"messageId do SendGrid", "template do provedor X", "status de entrega do WhatsApp" — e a
troca de fornecedor virar uma refatoração de negócio.

## Decisão

### 1. Porta na Application, adapter na Infrastructure

Toda integração externa é declarada como **interface na `Application`**, escrita no
vocabulário do CRM, e implementada como adapter na `Infrastructure`.

```
Application/Contracts/IEmailSender.cs                        ← casos de uso: o que dizer
Application/Communication/EmailComposer.cs                   ← compõe a mensagem
Application/Communication/Delivery/IEmailDeliveryChannel.cs  ← porta de entrega, única
Infrastructure/Email/SmtpEmailDeliveryChannel.cs             ← adapter, linguagem do provider
```

A porta descreve **o que o negócio quer** ("enviar a proposta X para o contato Y"), não
como o provider faz. Nenhum tipo do SDK do provider aparece em assinatura de porta, DTO,
entidade ou enum de domínio.

Repare que são **duas responsabilidades e uma só fronteira de saída**. `IEmailSender` é o
vocabulário dos casos de uso — "convide esta pessoa", "mande esta proposta". Ele não é uma
porta de provider: quem o implementa é `EmailComposer`, dentro da própria `Application`.
A fronteira externa é `IEmailDeliveryChannel`, e ela é uma só.

Enquanto as duas coisas moravam na mesma classe da `Infrastructure`, o texto de um convite
de acesso e a escolha entre STARTTLS e SSL eram vizinhos de linha. O custo não era
estético: qualquer teste sobre o **conteúdo** de uma mensagem precisava instanciar o
cliente SMTP junto.

### 2. Nenhum conceito de provider entra no domínio

Proibido em `Domain` e nos DTOs públicos da `Application`:

- enums de status específicos do provider;
- ids/handles opacos do provider como chave de negócio;
- campos batizados com o nome do fornecedor.

Quando é necessário guardar uma referência externa (id de mensagem, para reconciliar
entrega), ela é armazenada como **referência externa genérica** — um par
`(canal, referência)` no módulo de comunicação — e nunca como propriedade do agregado
comercial.

### 3. Falha de provider não derruba operação de negócio

Chamadas externas acontecem **fora da transação** e **depois** do commit
(ver [ADR-0003](adr-0003-transacoes-e-consistencia.md)). Uma falha de e-mail não pode
impedir que a proposta seja registrada como enviada se essa é a semântica desejada — ou,
se o envio for pré-condição, o fluxo é modelado com estado intermediário explícito
(`pendente de envio`) e retomado por scheduler idempotente.

Timeout, retry e circuit breaker vivem no adapter (o projeto já traz `Polly` na
`Application` para políticas declaradas), nunca espalhados no serviço de negócio.

### 4. Configuração de provider é configuração, não código

Endpoints, credenciais e chaves vêm de configuração/variáveis de ambiente, resolvidas na
composition root. Nenhum segredo em código, em `appsettings` versionado ou em teste.
Ausência de configuração obrigatória falha no startup, de forma explícita — não silencia.

### 5. Modo desabilitado é um adapter, não um `if`

Quando um canal pode estar desligado (e-mail em desenvolvimento, captcha em teste), a
composição registra um adapter no-op/bypass. O serviço de negócio não conhece a existência
de um "modo desligado".

### 6. Testabilidade

Toda porta externa é substituível por fake nos testes de integração, sem rede. Um teste
que precise de rede para passar é um teste mal desenhado, não um requisito de ambiente.

### 7. Adapters futuros (WhatsApp, Calendário)

Quando existirem, entram como adapters de conceitos que já existem — WhatsApp como mais um
`CommunicationChannel`, calendário como espelho externo de `Activity` — sem alterar agregados
comerciais. Contratos vazios “por precaução” ficam proibidos: a porta nasce com o caso real.

## Consequências

- **Positivas:** trocar provedor de e-mail é uma Issue de infraestrutura; o domínio
  permanece testável sem rede.
- **Custo aceito:** uma indireção a mais entre serviço e SDK.
- **Risco controlado:** a proibição de vocabulário de provider no domínio é verificável em
  revisão de PR e parcialmente pelo teste de arquitetura (pacotes proibidos em `Domain`).

## Não é escopo

- Message broker, fila distribuída ou worker externo.
- Webhooks de entrada de terceiros.
- Escolher fornecedores concretos de WhatsApp/Calendário.
