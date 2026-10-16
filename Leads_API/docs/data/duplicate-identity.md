# Identidade normalizada e deduplicação

Como o CRM decide que dois registros são a mesma coisa.

## Constraint forte vs. sinal

A distinção que sustenta o resto:

| Tipo | O que faz | Onde |
| --- | --- | --- |
| **Constraint forte** | Bloqueia o cadastro | `UX_Companies_Cnpj`, `UX_Contacts_CompanyId_Email` |
| **Sinal** | Sugere candidato, não impede nada | Nome, telefone, WhatsApp, domínio, nome+empresa |

CNPJ é constraint porque não existe "talvez": duas empresas com o mesmo CNPJ são a mesma
pessoa jurídica. Nome não é, porque homônimo existe — "Silva Transportes" em duas cidades são
duas empresas, e bloquear impediria um cadastro legítimo por causa de uma coincidência.

Falso positivo em constraint impede trabalho. Falso positivo em sinal custa um clique.

## Chaves normalizadas persistidas

`Lead`, `Company` e `Contact` guardam colunas `Normalized*` derivadas dos campos brutos:

| Entidade | Chaves |
| --- | --- |
| `Lead` | `NormalizedEmail`, `NormalizedPhone`, `NormalizedName`, `NormalizedCompany` |
| `Company` | `NormalizedName`, `NormalizedTradeName`, `NormalizedDomain` |
| `Contact` | `NormalizedName`, `NormalizedEmail`, `NormalizedPhone`, `NormalizedWhatsApp` |

**Persistidas, e não calculadas na consulta**, por duas razões:

1. **Índice.** A versão anterior carregava a tabela inteira e comparava em memória. Funciona
   com mil leads e derruba a API com cem mil — e `Leads` é a maior tabela do CRM, porque
   recebe formulário público.
2. **Garantia.** O valor é derivado dentro do próprio `ApplyData` da entidade, então criar,
   editar, mesclar, importar e converter usam a mesma normalização sem precisar lembrar
   disso. Não existe caminho que grave o campo bruto sem recalcular a chave.

A anonimização da LGPD também recalcula: registro anonimizado que continuasse casando pelo
telefone antigo ainda apontaria para a pessoa que pediu para sumir.

## Regras de comparação

Todas em `DuplicateNormalizer` (`Domain/Deduplication`).

- **Caixa**: minúsculo, cultura invariante.
- **Diacríticos**: removidos por decomposição Unicode (NFD), descartando marcas.
- **Espaço**: pontas removidas, sequências internas colapsadas em um.
- **Telefone**: só dígitos, com DDI `55` removido quando o número tem 12 ou 13 dígitos.
  E.164 completo exigiria saber o país de cada número, e o CRM não guarda isso. Número que
  não parece brasileiro fica como está: melhor não casar do que casar errado, porque o falso
  positivo aqui funde duas pessoas.
- **E-mail**: minúsculo e sem espaço, **nada além disso**. `joao.silva@x.com` e
  `joaosilva@x.com` são contas diferentes em quase todo provedor; a regra do ponto e do `+`
  é do Gmail, não do e-mail.
- **Domínio**: host em minúsculo, sem `www.`, sem porta, sem caminho. Subdomínio permanece —
  `loja.x.com` e `blog.x.com` podem ser negócios diferentes.

## Cruzamentos que o sinal faz

Casos reais de cadastro duplicado que a comparação campo-a-campo não pega:

- **Razão social × nome fantasia**: a mesma empresa entrou uma vez pelo nome do contrato e
  outra pelo nome da porta.
- **Telefone × WhatsApp**: mesmo número, campo diferente.

## Backfill (`CRM037`)

EXPAND + BACKFILL. As colunas nascem nulas e são preenchidas a partir dos campos brutos, que
não são alterados — a chave é derivada; o dado que a pessoa digitou continua sendo o dado.

O T-SQL do backfill reproduz `DuplicateNormalizer` caractere a caractere. Se as duas
implementações divergirem, o registro antigo nunca casa com o novo e a dedupe fica cega
justamente para o histórico, que é onde as duplicatas se acumulam.

Duas armadilhas encontradas ao escrever isso:

- **Colação accent-insensitive não remove acento.** Ela ignora acento ao *comparar* e o
  preserva ao converter. O que remove é converter para `varchar` por uma code page que não
  tem os caracteres acentuados (`é` não existe em CP1251, então vira `e`).
- **Funções auxiliares não podem sobreviver.** As quatro funções do backfill são criadas e
  removidas dentro da própria migration. Objeto técnico esquecido no banco vira dívida que
  ninguém sabe se pode apagar.

`DuplicateIdentityBackfillTests` não confere valores escritos à mão: compara cada coluna
gravada pela migration com o resultado de `DuplicateNormalizer` para o mesmo texto de
entrada. É a única forma de provar paridade em vez de medir a própria fixture.

---

## Prevenção nos pontos de entrada (Issue #34)

Encontrar duplicata **depois** que ela existe resolve metade do problema. O módulo de dedupe
achava candidatos e fazia merge, mas criar lead, empresa ou contato produzia o segundo
registro antes de qualquer aviso — e o usuário descobria uma semana depois.

### Um matcher, dois momentos

As regras agora recebem uma **identidade** (`LeadIdentity`, `CompanyIdentity`,
`ContactIdentity`) em vez de uma entidade. Com id, é a busca de duplicatas de um registro
existente; sem id, é a checagem antes de criar.

Não é conveniência: é a garantia de que a checagem de criação não vira uma segunda
implementação das mesmas regras. A segunda implementação diverge da primeira no primeiro
ajuste, que é exatamente o defeito que o módulo de dedupe existe para não ter.
`Preflight_e_busca_por_registro_existente_dao_a_mesma_resposta` compara as duas saídas.

### Peso dos sinais

Antes todos valiam igual: um CNPJ repetido e dois nomes parecidos chegavam na tela com a
mesma cara, e a pessoa tinha que reconstruir sozinha qual dos dois merecia atenção.

| Faixa | Sinais | Peso |
| --- | --- | ---: |
| **Identidade forte** | `cnpj`, `email_company` | 100 |
| Evidência forte | `email`, `domain` | 60, 45 |
| Evidência média | `phone`, `whatsApp`, `name_company`, `name_tradeName`, `tradeName` | 35–40 |
| Evidência fraca | `name` | 25 |

Um sinal forte decide sozinho. O resto **soma**, e não compete pelo máximo: mesmo telefone
**e** mesmo nome **e** mesmo domínio é outra coisa que só o telefone. Se o critério fosse o
máximo, três coincidências valeriam o mesmo que uma, e o candidato mais provável apareceria
com a mesma cara do mais improvável.

Sinal desconhecido vale pouco (`10`) em vez de zero: um sinal novo que ninguém pesou não pode
sumir do cálculo, senão vira candidato sem explicação nenhuma na tela.

### Confiança e ação

| Confiança | Quando | Ação |
| --- | --- | --- |
| `Exact` | Qualquer sinal forte | `Block` |
| `High` | Soma ≥ 70 | `Review` |
| `Medium` | Soma ≥ 40 | `Review` |
| `Low` | Abaixo disso | `Proceed` |

**Só identidade forte bloqueia.** Bloquear por evidência transformaria o CRM em um sistema
que recusa cadastro legítimo — dois contatos com o mesmo telefone de recepção, duas empresas
do mesmo grupo com o mesmo domínio — e a saída do usuário seria inventar um dado falso para
conseguir salvar. Um alerta que se pode ignorar preserva a decisão com quem tem o contexto.

Os dois bloqueios já existiam como constraint (`UX_Companies_Cnpj`,
`UX_Contacts_CompanyId_Email`); o que mudou é que o alerta e o bloqueio agora contam a mesma
história. Alertar e deixar seguir só adiaria o erro para o `INSERT`, com mensagem de banco em
vez de mensagem de negócio.

### Ignorar um falso positivo

`acknowledgedDuplicateOf` no cadastro de lead registra que alguém viu o alerta e decidiu
seguir. Lead com o mesmo e-mail não bloqueia de propósito — o cliente que escreve de novo três
meses depois é um lead legítimo — então o que fica é a **decisão**: quem tomou, sobre qual
candidato, no `AuditLog`. É o que dá resposta a "por que existem dois?" seis meses depois.

### Sugestão na conversão

`GET /api/v1/admin/leads/{id}/conversion-suggestions` procura empresa pelo nome informado no
lead **e pelo domínio do e-mail** — `joao@acme.com.br` e a empresa cadastrada com site
`acme.com.br` são a mesma conta. É o cruzamento que a pessoa faria de cabeça, se lembrasse de
procurar; quem não lembra cria a segunda empresa.

Contatos só aparecem depois que existe uma empresa candidata: contato duplicado fora da
empresa é outra pessoa até prova em contrário.

---

## Preview de impacto antes do merge (Issue #51)

`MergeResult` descreve o que foi feito **depois** da mutação. Merge é destrutivo do ponto de
vista lógico — o perdedor sai de circulação e os relacionamentos mudam de dono — e não tem
botão de desfazer. Confirmar sem ver o impacto é confirmar no escuro.

`POST /{winnerId}/merge/preview` (Lead, Company, Contact) devolve, sem alterar nada:

| O que traz | Por quê |
| --- | --- |
| Campos divergentes, com estratégia e valor resultante | `wouldChangeWinner` separa "os dois diferem" de "o valor do vencedor vai ser substituído" — é o que faz a pessoa parar e olhar |
| Contagem das relações que mudam de dono | O número que a pessoa precisa para dimensionar o que está confirmando |
| Bloqueios já detectáveis | Evita a sequência em que ela revisa tudo, confirma, e só então descobre que a operação nunca foi possível |
| `previewToken` | Impressão dos dois registros no instante do preview |

### Preview e merge não podem divergir

Os dois usam a mesma validação (`EnsureDistinctIds`, mesmo validador de request) e a mesma
decisão de campo — `Preview` chama o próprio `Choose` do merge em vez de reimplementá-lo. As
contagens ficam coladas aos métodos de reassociação no mesmo arquivo, de propósito: separá-las
faria a contagem e a mutação divergirem na primeira relação nova, e o preview passaria a
prometer um impacto que não é o que acontece. Um teste compara as duas saídas.

A contagem não usa `IgnoreQueryFilters`: o que o merge reassocia é o que está vivo. Linha com
soft delete não aparece na tela do vencedor depois, então contá-la assustaria o usuário com um
número que ele nunca vai ver.

### O token

Derivado das duas `RowVersion`, que o SQL Server troca a cada escrita. Devolvê-lo no merge
transforma "confirmei sobre um estado que mudou" em `409 merge_preview_stale`, em vez de uma
execução silenciosa sobre outra coisa.

É **opcional** de propósito: quem chama o merge direto, sem passar pelo preview, continua
funcionando. A proteção é para quem revisou o impacto, saiu para almoçar e confirmou depois.

A prova de que ele funciona vive no harness de SQL Server, e não na suíte de integração: o
provider in-memory nunca gera `RowVersion`, então lá as duas ficam vazias, a impressão nunca
muda, e o cenário passaria por vacuidade sem provar nada.

### Autorização

O preview exige **a mesma capability do merge**. Quem não pode unificar não precisa ver o
retrato lado a lado de dois registros — e o preview mostra os dois inteiros, não um resumo.
