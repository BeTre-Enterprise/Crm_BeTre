// @ts-check
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');

/**
 * Serviços de feature que ainda falam HTTP diretamente, em vez de usar o cliente gerado
 * a partir de `contracts/openapi.yaml`.
 *
 * Não é preferência de estilo: para boa parte das operações o contrato versionado ainda
 * declara `'200': description: ...` sem `content`/`schema`, então `ng-openapi-gen` produz
 * métodos que devolvem `void` e a feature perderia a tipagem do payload. Enquanto o
 * contrato não descrever a resposta, o HTTP manual é a opção honesta.
 *
 * A lista existe para que a dívida seja finita e visível: um serviço novo que não esteja
 * aqui falha o lint, forçando a escolha entre usar o cliente gerado ou declarar
 * explicitamente por que não dá. Cada Issue de módulo que enriquecer o contrato deve
 * remover a entrada correspondente.
 *
 * Ver docs/frontend/api-boundary.md.
 */
const SERVICES_WITH_LEGACY_MANUAL_HTTP = [
  // Login e refresh falam de cookie `HttpOnly` e de um fluxo de sessão que o contrato não
  // descreve como as demais operações; fica de fora por decisão, não por esquecimento.
  'src/app/core/auth/auth.service.ts',
  'src/app/features/activities/services/activities.service.ts',
  'src/app/features/admin-opportunity-stages/services/admin-opportunity-stages.service.ts',
  'src/app/features/audit/services/audit-logs.service.ts',
  'src/app/features/companies/services/companies.service.ts',
  'src/app/features/contacts/services/contacts.service.ts',
  'src/app/features/estimates/services/estimates.service.ts',
  'src/app/features/opportunities/services/opportunities.service.ts',
  'src/app/features/pricing-templates/services/pricing-templates.service.ts',
  'src/app/features/proposals/services/proposals.service.ts',
  'src/app/features/rate-card/services/rate-card.service.ts',
  'src/app/features/service-catalog/services/service-catalog.service.ts',
  'src/app/shared/entity-context/services/entity-attachments.service.ts',
  'src/app/shared/entity-context/services/timeline.service.ts',
];

module.exports = defineConfig([
  {
    ignores: ['src/app/core/api/generated/**/*'],
  },
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@angular-eslint/directive-selector': [
        'error',
        {
          type: 'attribute',
          prefix: 'app',
          style: 'camelCase',
        },
      ],
      '@angular-eslint/component-selector': [
        'error',
        {
          // `attribute` é permitido para componentes que precisam viver em um elemento
          // semântico específico — um cabeçalho ordenável tem que ser o próprio `<th>`
          // para que `aria-sort` fique onde o leitor de tela procura.
          type: ['element', 'attribute'],
          prefix: 'app',
          style: 'kebab-case',
        },
      ],
    },
  },
  {
    // Fronteira do cliente de API: quem consome a API consome pelo cliente gerado.
    //
    // `core/` estava fora da regra, e era exatamente onde moravam os serviços de API. O de
    // busca global chamava `HttpClient` direto e declarava os próprios tipos: quando a API
    // trocou `type` por `entityType`, nada quebrou na compilação — a tela só teria parado de
    // encontrar qualquer coisa em produção.
    files: ['src/app/core/**/*.ts', 'src/app/features/**/*.ts', 'src/app/shared/**/*.ts'],
    ignores: [...SERVICES_WITH_LEGACY_MANUAL_HTTP, '**/*.spec.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [
            {
              name: '@angular/common/http',
              importNames: ['HttpClient'],
              message:
                'Use o cliente gerado em @core/api/generated. Se o contrato ainda não descreve a resposta desta operação, enriqueça contracts/openapi.yaml ou adicione este arquivo à lista em eslint.config.js com a justificativa. Ver docs/frontend/api-boundary.md.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {},
  },
]);
