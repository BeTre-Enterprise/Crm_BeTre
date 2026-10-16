# ADR-0004 — Timeline comercial vs. AuditLog técnico e emissão de eventos

- **Status:** Aceita
- **Epic:** E01 (define), E03 / E06 / E13 (consomem)
- **Issue:** Leads_API#16

## Contexto

Existem hoje duas trilhas de histórico com propósitos diferentes que tendem a se
confundir: `AuditLogs` (registro técnico de ações) e `OpportunityTimelineEvents` (fatos
comerciais de uma oportunidade). A Epic E06 generaliza a timeline para Lead, Empresa,
Contato e Oportunidade; a E03 aprofunda a auditoria; a E13 acrescenta comunicação.

Se as duas colapsarem em uma só estrutura, ou o histórico comercial vira um log ilegível,
ou a auditoria perde valor de compliance por ser filtrada para "ficar bonita na tela".

## Decisão

### 1. São dois conceitos distintos e permanecem separados

| | **AuditLog** | **Timeline comercial** |
| --- | --- | --- |
| Pergunta que responde | "Quem alterou o quê, quando, a partir de onde?" | "O que aconteceu com este negócio?" |
| Público | Segurança, compliance, suporte técnico | Time comercial, gestão |
| Conteúdo | Ação, ator, recurso, before/after, IP, correlation id | Fato de negócio legível, com referência ao registro relacionado |
| Granularidade | Toda ação relevante, inclusive administrativa | Só o que um humano quer ver no histórico do relacionamento |
| Redação | Redaction de dados sensíveis, retenção definida | Sem PII além do necessário; respeita LGPD |
| Origem | Interceptação transversal | Emissão explícita pelo módulo dono do fato |
| Editável | Nunca | Nunca |

**Proibido:** usar `AuditLogs` como fonte da tela de histórico comercial, e usar a timeline
como evidência de auditoria. Um fato pode gerar os dois registros — nunca um servindo de
substituto do outro.

### 2. A timeline é derivada, nunca fonte de verdade

O estado do negócio vive nos agregados (`Lead.Status`, `Opportunity.StageId`,
`Proposal.Status`). A timeline **registra** que a transição ocorreu; ela não é consultada
para decidir uma regra. Apagar a timeline não pode mudar o comportamento do sistema — só
empobrecer o histórico.

Consequência: nenhuma query de negócio (`pipeline`, `forecast`, `dashboard`,
`elegibilidade`) lê a timeline.

### 3. Emissão explícita, dentro da mesma transação

O módulo dono do fato emite o evento por uma porta do módulo `Timeline`, na mesma unidade
de trabalho da mutação (ver [ADR-0003](adr-0003-transacoes-e-consistencia.md)). Não há
descoberta mágica por interceptação de `SaveChanges` para a timeline: o que entra no
histórico comercial é uma decisão de produto, e decisões de produto são explícitas no
código do módulo.

O AuditLog, ao contrário, **é** transversal e pode ser capturado por infraestrutura, já que
seu critério é técnico ("ação sobre recurso"), não editorial.

### 4. Um fato de timeline é imutável e autoexplicativo

Cada fato carrega, no mínimo: tipo do evento, entidade-alvo (tipo + id), momento, ator
(quando houver), um resumo legível e uma referência opcional ao registro relacionado
(atividade, proposta, e-mail). O resumo é gravado no momento do fato — não é recomposto na
leitura a partir do estado atual, porque o estado atual muda e o histórico não pode mudar
junto.

Fatos não são atualizados nem apagados. Correção se faz com um novo fato.

### 5. Cross-entity por natureza

A timeline é consultada por entidade-alvo **e** por relacionamento: o histórico de uma
Empresa inclui fatos dos seus Contatos e Oportunidades. A resolução desse fan-out é
responsabilidade do módulo `Timeline` (na leitura), não dos emissores — quem emite declara
apenas o alvo direto do fato.

### 6. Comunicação entra na timeline como fato, não como caixa de entrada

E-mails e mensagens enviadas viram fatos de timeline com referência ao registro de
comunicação. A timeline não armazena corpo de mensagem nem anexos; ela referencia.

### 7. Retenção

AuditLog tem política de retenção e redaction próprias (E03). A timeline comercial é
histórico de negócio e **não** é expurgada por rotina — sua remoção só ocorre por pedido
LGPD sobre o titular, tratado pelo módulo `Lgpd`.

## Consequências

- **Positivas:** a tela 360º pode ser desenhada para leitura humana sem negociar com
  requisitos de compliance; a auditoria pode ser endurecida sem poluir a UX.
- **Custo aceito:** dois registros para alguns fatos. É intencional e barato.
- **Risco controlado:** emissão explícita significa que um lifecycle pode "esquecer" de
  emitir — por isso `Leads_API#81` conecta os emitters de forma sistemática e com testes.

## Não é escopo

- Event sourcing.
- Reconstruir estado a partir da timeline.
- Unificar as duas trilhas em uma tabela com discriminador.
