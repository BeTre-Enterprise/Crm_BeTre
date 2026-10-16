# Modelo operacional do CRM

Este documento explica o papel de cada tela/dado principal no fluxo comercial do Crm_BeTre.

## Fluxo principal

1. Lead entra por cadastro manual, formulário público ou importação.
2. Lead é qualificado e pode gerar empresa, contato e oportunidade.
3. Oportunidade concentra a negociação real no pipeline.
4. Estimativa simula escopo, horas, custo e preço antes da oferta final.
5. Proposta é a oferta comercial enviada ao cliente.
6. Proposta aceita fecha a oportunidade como ganha; proposta rejeitada pode marcar a oportunidade como perdida.

Atividades, notas, anexos e timeline acompanham essas entidades para registrar histórico operacional.

## Lead

Lead é um sinal inicial de interesse. Normalmente ainda não está totalmente qualificado.

Use Leads para:

- capturar interessados;
- registrar origem, mensagem, consentimento e primeira triagem;
- atribuir responsável;
- qualificar ou descartar antes de virar negociação.

Relação: um lead qualificado pode originar uma empresa, um contato e uma oportunidade.

## Empresa

Empresa é a organização ou conta comercial. Ela permanece no CRM mesmo depois de uma negociação terminar.

Use Empresas para:

- centralizar CNPJ, segmento, site e dados institucionais;
- ver contatos vinculados;
- acompanhar oportunidades, notas, anexos e timeline da conta.

Relação: uma empresa pode ter vários contatos e várias oportunidades.

## Contato

Contato é uma pessoa real dentro de uma empresa ou relacionamento comercial.

Use Contatos para:

- registrar nome, e-mail, telefone, cargo e preferências;
- indicar contato principal de uma oportunidade;
- separar pessoa física de empresa e de lead.

Diferença para Lead: lead é entrada inicial e pode ser incompleto; contato é uma pessoa já estruturada no CRM.

## Oportunidade

Oportunidade é a negociação qualificada. Ela representa uma chance comercial com valor, etapa, probabilidade e responsável.

Use Oportunidades para:

- controlar o pipeline;
- mover etapas do funil;
- registrar valor esperado e data prevista de fechamento;
- conectar estimativas e propostas ao negócio.

Relação: uma oportunidade pode ter estimativas e propostas.

## Estimativa

Estimativa é o orçamento interno/preliminar. Ela ajuda a calcular escopo, horas, custo, markup, desconto, ajuste e preço final.

Use Estimativas para:

- montar composição por papel/hora;
- validar premissas e fora de escopo;
- aprovar um snapshot comercial antes da proposta;
- testar cenários sem enviar algo ao cliente.

Diferença para Proposta: estimativa é cálculo e preparação; proposta é documento/oferta comercial para o cliente.

## Proposta

Proposta é a oferta comercial final enviada ao cliente. Ela guarda versão, validade, status, itens comerciais, anexos e decisão.

Use Propostas para:

- gerar oferta a partir de oportunidade ou estimativa aprovada;
- enviar, aceitar ou rejeitar;
- preservar o snapshot comercial usado na negociação;
- fechar oportunidade como ganha quando aceita.

## Templates de preço

Template de preço é um preset de política comercial. Ele não é uma oferta por si só.

Use Templates para:

- reaproveitar markup, desconto, ajuste e moeda;
- acelerar criação de estimativas e propostas recorrentes;
- padronizar políticas comerciais por tipo de venda.

## Catálogo de serviços

Catálogo de serviços contém itens vendáveis reutilizáveis.

Use o Catálogo para:

- padronizar nome, descrição e tags de serviços;
- evitar digitação repetida nos itens comerciais;
- manter ofertas consistentes entre propostas.

## Tabela de preços e cargos

Cargos definem papéis técnicos/comerciais usados em composição de horas. Tabela de preços define custo ou valor/hora por papel, senioridade e moeda.

Use esses módulos para:

- alimentar cálculos de estimativas;
- manter custos internos consistentes;
- separar regra de preço de cada orçamento.

## Pipeline e etapas do funil

Pipeline mostra oportunidades por etapa. Etapas do funil definem a ordem e se a etapa está ativa.

Use para:

- acompanhar volume por fase;
- mover oportunidades;
- ajustar a estrutura comercial sem alterar dados históricos.

## Atividades

Atividades são tarefas, follow-ups e compromissos vinculados a lead, empresa, contato ou oportunidade.

Use para:

- planejar próximos passos;
- registrar interações;
- controlar atrasos e prioridades.

## Administração, auditoria e LGPD

Usuários e papéis controlam acesso. Logs de auditoria registram ações relevantes. LGPD cobre exportação, anonimização e retenção de dados pessoais.

Use essas áreas para governança, segurança e operação administrativa.
