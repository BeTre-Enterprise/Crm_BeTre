# Seams de plataforma: quem é dono de cada configuração

Mapa de onde cada coisa configurável mora hoje, quem responde por ela, e o que precisaria
mudar no dia em que houver mais de uma organização. Complementa a
[ADR-0010](adr-0010-seams-para-saas-futuro.md) (por que preservar seams).

**Nada aqui está implementado para múltiplas organizações.** O documento existe para que
código novo não feche portas sem querer, e para que a implementação futura seja uma lista de
adapters e não uma varredura.

## A regra que sustenta todas as outras

Configuração se resolve na **composition root** — `Program.cs` e a `Infrastructure` — e chega
ao resto por porta. `Domain` e `Application` não leem ambiente, arquivo de configuração nem
`HttpContext`.

Não é purismo de camada. Enquanto uma leitura de ambiente mora dentro de uma regra, ela é a
mesma resposta para todo mundo; trocar a resposta por organização vira alteração no meio do
código, e não uma implementação diferente de uma porta que já existe.

Isso agora é teste, não convenção: `LayerDependencyTests.Dominio_e_aplicacao_nao_leem_configuracao_do_ambiente`.
Ele nasceu de um caso real — o renderizador de proposta lia `BETRE_PDF_BROWSER_PATH` e sondava
caminhos fixos de Windows e Linux, ou seja, a camada de aplicação decidindo onde a Microsoft
instala o Edge.

## O mapa

| Assunto | Porta (Application) | Dono hoje (Infrastructure/Web) | O que muda com tenancy |
| --- | --- | --- | --- |
| Arquivos e anexos | `IAttachmentFileStorage` | storage local/objeto | prefixo `{tenantId}/` na chave nova; **chave antiga continua válida** |
| PDF de proposta | `IPdfBrowserLocator` | `InstalledPdfBrowserLocator` | nada: navegador é recurso da máquina, não do cliente |
| Marca no documento | `IProposalBrandingAssets` | `ProposalBrandingAssets` | logo e cores passam a vir do tenant |
| URL pública de proposta | `IFrontendUrlProvider` | `FrontendUrlProvider` | domínio por tenant vira outra resolução da mesma porta |
| Envio de e-mail | `IEmailDeliveryChannel` | `SmtpEmailDeliveryChannel` | remetente e credencial por tenant |
| Sessão e token | serviços de auth | JWT, refresh cookie, lockout | ver §identidade da ADR-0013 |
| Jobs de relacionamento | serviço de automação | `RelationshipAutomationHostedService` | itera tenants; chave de idempotência ganha o tenant |
| Observabilidade | — | `RequestContextExtensions`, `RequestLogSanitizer` | `tenantId` entra no escopo de log junto do `requestId` |
| Cache | — | não existe | quando existir, tenant **na frente** da chave |

## Os quatro que merecem atenção

### Marca: o que saiu está congelado, o que se re-renderiza não

Vale registrar como funciona hoje, porque é fácil supor o contrário. `ProposalDocumentSnapshot`
carrega proposta, cliente e instante — **não** carrega a marca. Ela é resolvida por
`IProposalBrandingAssets` na hora de desenhar. Logo, trocar a identidade visual muda a
aparência de qualquer proposta re-renderizada, inclusive antiga.

Isso não é um defeito, porque o documento que de fato saiu da empresa não é o re-render: ao
enviar, o PDF é arquivado como anexo (`ArchiveProposalPdfAsync`). É o arquivo que preserva a
história, conforme a [ADR-0005](adr-0005-arquivos-e-documentos.md) — e é por isso que a §
anterior insiste que chave de anexo antiga não pode ser reescrita.

O que precisa continuar verdadeiro para tenancy: a marca chega por **porta**, nunca por
constante no renderizador. Com um cliente por instalação, `ProposalBrandingAssets` devolve a
marca da BeTre; com vários, devolve a do tenant. O renderizador não muda.

### Feature flags: não existem, e é uma decisão

Nenhuma. Comportamento novo entra por capability quando é permissão, ou por configuração da
organização quando é preferência. Flag booleana global é a terceira via que espalha `if` por
regra de negócio e nunca é removida.

A única chave de liga/desliga é `COMMUNICATION_AUTOMATION_ENABLED`, e ela é operacional, não
de produto: existe para o job não disparar sozinho em ambiente novo, e o padrão é desligado.

### Jobs: o risco não é vazar, é sumir

O agendador de relacionamento é idempotente por
`DeliveryIdempotency.KeyFor(ruleId, contactId, ano, canal)`. Sem o tenant nessa chave, dois
clientes com aniversariantes no mesmo dia disputariam a mesma chave — não haveria vazamento de
dado, mas **um dos dois deixaria de receber**, silenciosamente. É a falha mais difícil de
notar da lista.

### Link público: o token autoriza, o tenant não

`ProposalShareLinks.TokenHash` é único globalmente e continua sendo. O tenant é derivado da
proposta que o token aponta, **nunca de parâmetro na URL**. Aceitar tenant vindo da URL num
endpoint anônimo seria construir o vazamento em vez de evitá-lo.

## Checklist para o dia da implementação

Nenhum destes existe hoje, e nenhum deles é opcional depois:

- [ ] **Inventário automático**: teste que falha quando entidade tenant-owned nova não tem
      `TenantId` nem filtro global. Lê o `DbContext`, não uma lista mantida à mão — como
      `SchemaInventoryTests` já faz para outra coisa.
- [ ] **Vazamento por endpoint**: com dois tenants semeados, toda rota que recebe id responde
      **404** para id do outro tenant. Não 403: 403 confirma que o registro existe.
- [ ] **`IgnoreQueryFilters`**: nenhuma chamada fora de manutenção explícita e nomeada.
- [ ] **Jobs**: cada tenant processado isoladamente; chave de idempotência com tenant.
- [ ] **Arquivos**: chave nova com prefixo; chave antiga ainda resolve. Anexo e proposta
      histórica que somem depois de uma migração são perda de dado, não migração.
- [ ] **Logs**: `tenantId` no escopo, e nenhum dado pessoal junto (a regra de
      `RequestLogSanitizer` continua valendo).

O risco maior não é a consulta nova — é a antiga. Todo repositório escrito antes da tenancy
assume uma organização e passa a estar certo por acidente. Por isso o primeiro item é
inventário automático, e não revisão de código.

## O que não está aqui

Cobrança, provisionamento, self-service, marketplace e plataforma administrativa. Nenhum deles
é seam: são produto, e produto se decide quando houver cliente.
