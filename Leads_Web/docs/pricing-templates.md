# Pricing templates

## Rotas

- `/app/pricing-templates`: lista de presets comerciais.
- `/app/pricing-templates/new`: criação de template.
- `/app/pricing-templates/:id`: detalhe e leitura do preset.
- `/app/pricing-templates/:id/edit`: edição.

## Objetivo

Pricing templates são presets comerciais para padronizar ofertas recorrentes. Eles concentram valores padrão de markup, desconto e ajuste, preparando o CRM para aplicar esses parâmetros em estimates e proposals sem exigir digitação repetitiva.

## Campos principais

- `name`: nome operacional do preset.
- `description`: contexto de uso do template.
- `currency`: moeda, com default operacional `BRL`.
- `defaultMarkupPercent`: percentual comercial sobre custo interno.
- `defaultDiscountAmount`: desconto padrão.
- `defaultAdjustmentAmount`: imposto ou ajuste comercial padrão.
- `isActive`: controla se o template segue disponível para novos usos.

Na UI, markup é editado como percentual humano, por exemplo `30%`. Antes de enviar para a API, o frontend converte para a fração esperada pelo backend, por exemplo `0.3`.

## Ativo vs inativo

Templates ativos ficam disponíveis para seleção futura em estimates/proposals.

Templates inativos permanecem consultáveis para histórico e auditoria operacional, mas não devem aparecer como preset ativo em novos fluxos. A desativação não altera estimates ou proposals já criadas.

## Permissões

- `Admin`: consulta, cria, edita e desativa.
- `Comercial`: consulta, cria, edita e desativa.
- `Leitura`: consulta apenas.

A UI esconde ações de escrita para `Leitura`, mas a autorização definitiva continua no backend.

## Reuso

`PricingTemplateSelect` fica disponível para uso futuro em formulários comerciais. Por padrão ele carrega apenas templates ativos.
