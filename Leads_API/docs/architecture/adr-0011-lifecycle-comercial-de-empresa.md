# ADR-0011 — Lifecycle comercial de Empresa

- **Status:** Aceita
- **Epic:** E04 (Domínio CRM e integridade de dados)
- **Issue:** Leads_API#52

## Contexto

Empresa é a Account B2B central do CRM. A pergunta em aberto é se ela precisa de uma
classificação comercial explícita — `Prospect`, `Cliente`, `Parceiro`, `Ex-cliente` — para
sustentar Empresa 360º (E06), segmentação, automações de relacionamento (E13) e métricas
de gestão (E12).

Hoje `Company` tem identidade (`Name`, `TradeName`, `Cnpj`, `Website`), firmografia
(`Industry`, `SizeRange`), responsável (`OwnerUserId`), `Notes` e o par
`IsArchived`/`IsDeleted` do lifecycle de registro (ADR-0008, `docs/data/lifecycle-matrix.md`).
Nenhum campo diz em que ponto da relação comercial a conta está.

A tentação é adicionar um enum e resolver. O custo desse enum não é o campo: é que alguém
precisa mantê-lo correto para sempre, em todo caminho que muda a relação — e nenhum CRM
que já vi consegue.

## Decisão

**(B) Não criar classificação comercial agora.** O estado comercial de uma empresa é
**derivado**, não declarado.

### Por que derivado

As quatro classificações são perguntas sobre fatos que o CRM já registra:

| Classificação | Pergunta que ela responde | Fato que já existe |
| --- | --- | --- |
| `Cliente` | Fechamos negócio com esta conta? | Existe `Opportunity` com `Status = Won` |
| `Prospect` | Estamos tentando? | Existe oportunidade aberta, e nenhuma ganha |
| `Ex-cliente` | Fechamos, e faz tempo | Última oportunidade ganha é antiga, sem nada aberto |
| `Parceiro` | Relação não é de venda | **Não existe fato que responda** |

Três das quatro têm resposta no banco hoje. Declará-las num campo cria uma segunda verdade
que só é confiável enquanto alguém a atualiza: a oportunidade fecha como ganha e a empresa
continua marcada `Prospect` até que uma pessoa lembre. A partir daí, todo relatório que
confia no campo está errado, e o erro é silencioso.

Derivar não tem esse problema: a resposta muda no instante em que o fato muda, porque ela
**é** o fato.

### `Parceiro` é o caso que justificaria o campo — e ainda não

`Parceiro` não deriva de nada. É uma relação que existe fora do funil de venda, e nenhuma
tabela a registra. Se a BeTre precisar distingui-la, é aqui que um campo explícito passa a
valer a pena.

Mas o gatilho é operacional, não teórico: só quando existir uma operação que **trate**
parceiro diferente — uma automação que não dispara, um relatório que separa, um fluxo de
indicação. Enquanto for só rótulo, `CommercialSource = parceiro` no lead que veio da
indicação já registra o que importa: de onde veio o negócio.

### O que isso significa na prática

- **Empresa 360º (E06)** monta a leitura comercial a partir do que ela já agrega:
  oportunidades por status, propostas, atividades, timeline. A "classificação" aparece como
  leitura da seção, não como campo do cabeçalho.
- **Métricas (E12)** agrupam por fato — ganho, aberto, período — e não por rótulo.
- **Automações (E13)** disparam por evento (proposta aceita, oportunidade parada há N dias),
  não por estado declarado. Evento é verificável; estado declarado é promessa.
- **Segmentação** usa firmografia (`Industry`, `SizeRange`) e comportamento comercial, que
  já existem.

## Consequências

**A favor**

- Nenhuma migration, nenhum backfill, nenhuma empresa recebendo classificação inventada.
  Migrar as empresas existentes exigiria decidir o que fazer com quem não tem oportunidade
  nenhuma — e qualquer decisão ali seria dado fabricado.
- Nenhum estado que envelhece em silêncio.
- O CRM continua com uma coisa a menos para manter correta.

**Contra**

- A leitura "quantos clientes temos" custa uma consulta com join, não um `WHERE`. Se virar
  gargalo, o caminho é read model (E12), não coluna denormalizada mantida à mão.
- `Parceiro` fica sem representação até que exista operação que dependa disso.
- Uma empresa que virou cliente por fora do CRM (contrato fechado sem oportunidade
  registrada) não aparece como cliente. Isso é sintoma de operação fora do CRM, e a correção
  é registrar a oportunidade — não criar um campo para contornar o buraco.

## Se um dia a decisão mudar

Quem reabrir esta ADR precisa trazer a operação concreta que o estado derivado não atende.
E a implementação tem obrigações:

1. **Múltiplo, não exclusivo.** `Parceiro` e `Cliente` coexistem — uma consultoria que
   indica negócio também compra. Enum de valor único erra já no primeiro caso real.
2. **Transições explícitas e auditadas.** Toda mudança passa por método de domínio com
   `AuditLog`, como o resto do CRM.
3. **Backfill sem invenção.** Só classifica o que tem evidência: empresa com oportunidade
   ganha vira `Cliente`. O resto fica **nulo** — "não sabemos" é uma resposta honesta, e
   `Prospect` por padrão seria dado fabricado no primeiro dia.
4. **Não substitui o derivado.** O campo registra o que não deriva de nada. `Cliente`
   continua saindo do fato, senão volta a existir a segunda verdade que esta ADR evita.

## Fora de escopo

Tags customizáveis, segmentação estilo Salesforce e qualquer classificação genérica sem
regra de transição — que é exatamente o que esta ADR existe para não deixar entrar por
conveniência.
