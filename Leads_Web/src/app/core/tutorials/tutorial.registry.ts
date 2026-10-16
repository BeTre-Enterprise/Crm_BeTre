import type { AuthRole } from '@core/auth/auth.models';

import type { TutorialDefinition, TutorialStep } from './tutorial.models';

export const TUTORIAL_VERSION = '2026.06';

const ALL_ROLES: readonly AuthRole[] = ['Admin', 'GestorComercial', 'Comercial', 'Leitura'];
const ADMIN: readonly AuthRole[] = ['Admin'];
const COMMERCIAL_MANAGERS: readonly AuthRole[] = ['Admin', 'GestorComercial'];
const AUDIT_READERS: readonly AuthRole[] = ['Admin', 'GestorComercial', 'Leitura'];

const sharedListSteps = (
  purpose: string,
  actions: string,
  insights: string,
  filters: string,
): readonly TutorialStep[] => [
  {
    id: 'overview',
    eyebrow: 'Visão da tela',
    title: purpose,
    description: insights,
    selector: '[data-tour="page-header"]',
    placement: 'bottom',
  },
  {
    id: 'filters',
    eyebrow: 'Leitura rápida',
    title: 'Refine o que precisa acompanhar',
    description: filters,
    selector: '[data-tour="page-filters"]',
    placement: 'bottom',
  },
  {
    id: 'content',
    eyebrow: 'Fluxo natural',
    title: 'Transforme informação em ação',
    description: actions,
    selector: '[data-tour="page-data"], [data-tour="page-content"]',
    placement: 'top',
  },
];

const moduleTour = (
  id: string,
  title: string,
  category: TutorialDefinition['category'],
  route: string,
  summary: string,
  purpose: string,
  actions: string,
  insights: string,
  filters: string,
  options: {
    roles?: readonly AuthRole[];
    routePrefixes?: readonly string[];
    extraSteps?: readonly TutorialStep[];
  } = {},
): TutorialDefinition => ({
  id,
  title,
  category,
  route,
  routePrefixes: options.routePrefixes ?? [route],
  roles: options.roles ?? ALL_ROLES,
  summary,
  steps: [...sharedListSteps(purpose, actions, insights, filters), ...(options.extraSteps ?? [])],
});

export const TUTORIALS: readonly TutorialDefinition[] = [
  {
    id: 'onboarding',
    title: 'Primeiros passos no BeTre',
    summary: 'Conheça a navegação, a busca e o fluxo recomendado para começar.',
    category: 'Geral',
    route: '/app/dashboard',
    roles: ALL_ROLES,
    steps: [
      {
        id: 'welcome',
        eyebrow: 'Bem-vindo ao Crm_BeTre',
        title: 'Sua operação comercial em um só lugar',
        description:
          'Acompanhe leads, contas, oportunidades, atividades, estimativas e propostas com contexto e rastreabilidade.',
        placement: 'center',
      },
      {
        id: 'navigation',
        eyebrow: 'Navegação principal',
        title: 'Módulos organizados por objetivo',
        description:
          'O menu está em quatro andares, do que se usa todo dia ao que se configura uma vez: Meu dia, Clientes e negócios, Catálogo e configuração e Administração. No celular, abra-o pelo botão no topo.',
        selector: '[data-tour="sidebar-navigation"], [data-tour="mobile-menu"]',
        placement: 'right',
      },
      {
        id: 'search',
        eyebrow: 'Busca global',
        title: 'Encontre contas, contatos e oportunidades',
        description:
          'Abra a busca por “Ctrl K” (ou “/”) e digite duas letras. Ela procura em tudo o que você tem permissão para ver, agrupa por tipo e abre o registro com Enter — sem tirar a mão do teclado.',
        selector: '[data-tour="global-search"]',
        placement: 'bottom',
      },
      {
        id: 'create',
        eyebrow: 'Cadastrar sem perder o lugar',
        title: 'Criar empresa, contato, atividade ou negócio',
        description:
          'O botão “Criar” abre uma gaveta ao lado do que você está lendo. Quando você cria a partir de uma conta ou de um negócio, o vínculo já vem preenchido — e no fim você escolhe abrir o registro novo ou continuar de onde parou.',
        selector: '[data-tour="quick-create"]',
        placement: 'right',
      },
      {
        id: 'notifications',
        eyebrow: 'Atenção operacional',
        title: 'Aja a partir dos alertas',
        description:
          'As notificações reúnem lembretes e eventos que pedem acompanhamento. Marque como lidas conforme resolver.',
        selector: '[data-tour="notifications"]',
        placement: 'bottom',
      },
      {
        id: 'account',
        eyebrow: 'Sua conta',
        title: 'Perfil e preferências sempre acessíveis',
        description:
          'No avatar você encontra seu perfil, configurações, privacidade e ações permitidas pelo seu papel.',
        selector: '[data-tour="profile-menu"]',
        placement: 'bottom',
      },
      {
        id: 'dashboard',
        eyebrow: 'Comece pelo Painel',
        title: 'Priorize antes de executar',
        description:
          'O Painel resume indicadores, funil e sinais de atenção. Use-o para decidir onde concentrar o trabalho do dia.',
        selector: '[data-tour="page-content"]',
        placement: 'center',
      },
      {
        id: 'help',
        eyebrow: 'Ajuda contínua',
        title: 'Reabra qualquer tutorial quando precisar',
        description:
          'O botão de ajuda permite rever este onboarding, iniciar o tour da tela atual ou explorar outros módulos.',
        selector: '[data-tour="tutorial-help"]',
        placement: 'bottom',
      },
      {
        id: 'finish',
        eyebrow: 'Tudo pronto',
        title: 'Comece pela prioridade mais importante',
        description:
          'Revise o Painel, organize as próximas atividades e mantenha o pipeline atualizado para preservar uma leitura confiável.',
        placement: 'center',
      },
    ],
  },
  moduleTour(
    'dashboard',
    'Painel',
    'Meu dia',
    '/app/dashboard',
    'Indicadores, sinais de atenção e leitura do funil.',
    'Aqui você acompanha a saúde da operação comercial.',
    'Use as abas Minha operação, Visão CRM e Pipeline para alternar entre prioridades pessoais, indicadores gerais e distribuição do funil.',
    'Os cards mostram volume, valor, conversão e pontos que merecem atenção para orientar a priorização.',
    'Ajuste período e responsável para comparar recortes sem perder o contexto.',
  ),
  moduleTour(
    'my-work',
    'Minha operação',
    'Meu dia',
    '/app/my-work',
    'Agenda, prioridades e entregas sob sua responsabilidade.',
    'Esta visão concentra o trabalho comercial atribuído a você.',
    'Abra a agenda ou crie uma atividade a partir dos sinais de atenção e dos próximos compromissos.',
    'Você identifica pendências, oportunidades e entregas que precisam de ação imediata.',
    'Use período e responsável para revisar sua carteira ou, quando permitido, apoiar outro usuário.',
  ),
  moduleTour(
    'leads',
    'Leads',
    'Clientes e negócios',
    '/app/leads',
    'Triagem e evolução de potenciais clientes.',
    'Leads são entradas comerciais que ainda precisam ser triadas e qualificadas.',
    'Abra um lead para atribuir responsável, qualificar, descartar ou evoluir o registro para empresa, contato e oportunidade.',
    'Prioridade e score dizem quem precisa de alguém primeiro; o score abre a composição para explicar por quê.',
    'Os recortes respondem as perguntas do dia — novos, para qualificar, sem responsável, sem atividade recente — e ficam na URL para você compartilhar a mesma fila.',
  ),
  moduleTour(
    'companies',
    'Empresas',
    'Clientes e negócios',
    '/app/companies',
    'Carteira de contas e contexto de relacionamento.',
    'Empresas são o centro do relacionamento com contatos, oportunidades e histórico.',
    'Abra uma conta para consultar contexto, contatos vinculados, ownership, duplicidades e situação cadastral.',
    'A listagem permite ler rapidamente carteira, responsável, indústria, porte e status.',
    'Use busca, situação e responsável para segmentar a carteira comercial.',
  ),
  moduleTour(
    'contacts',
    'Contatos',
    'Clientes e negócios',
    '/app/contacts',
    'Pessoas, cargos e vínculos com as contas.',
    'Contatos representam as pessoas envolvidas no relacionamento comercial.',
    'Abra um contato para revisar empresa, cargo, canais, responsável e se ele é o contato principal.',
    'O vínculo com empresa e função ajuda a mapear influência, relacionamento e próximos interlocutores.',
    'Filtre por empresa, responsável ou situação para preparar follow-ups e localizar decisores.',
  ),
  moduleTour(
    'opportunities',
    'Oportunidades',
    'Clientes e negócios',
    '/app/opportunities',
    'Negócios, valor, probabilidade e previsão de fechamento.',
    'Oportunidades registram negócios em andamento e seu avanço comercial.',
    'Abra um negócio para atualizar etapa, categoria, responsável, probabilidade, valor e resultado.',
    'Valor ponderado, previsão e estágio ajudam a priorizar negociações com maior impacto ou risco.',
    'Use etapa, empresa, responsável, status e período para revisar o pipeline em lista.',
  ),
  moduleTour(
    'pipeline',
    'Pipeline',
    'Clientes e negócios',
    '/app/opportunities/board',
    'Board Kanban para acompanhar o avanço dos negócios.',
    'O Pipeline mostra visualmente em que etapa cada oportunidade está.',
    'Mova cartões entre colunas para registrar avanço e abra o negócio quando precisar atualizar detalhes.',
    'Quantidade, valor total e valor ponderado revelam concentração, gargalos e potencial de fechamento.',
    'Use os filtros do board para analisar responsáveis, empresas e recortes relevantes.',
    { routePrefixes: ['/app/opportunities/board'] },
  ),
  moduleTour(
    'activities',
    'Atividades',
    'Meu dia',
    '/app/activities',
    'Agenda, follow-ups, reuniões e tarefas.',
    'Atividades organizam as próximas ações comerciais e o que já foi executado.',
    'Alterne entre Semana, Lista e Atrasadas; abra uma atividade para concluir, editar ou revisar seus vínculos.',
    'Você identifica carga da semana, pendências vencidas, prioridade e responsável pela execução.',
    'Filtre por status, responsável e semana para preparar a agenda e reduzir atrasos.',
  ),
  moduleTour(
    'estimates',
    'Estimativas',
    'Clientes e negócios',
    '/app/estimates',
    'Horas, custos e preço comercial antes da proposta.',
    'Estimativas estruturam esforço, papéis e condições comerciais de uma oportunidade.',
    'Monte linhas por papel, revise horas e valores, aprove a estimativa e converta-a em proposta.',
    'Status, horas, custo e total permitem comparar cenários e validar rentabilidade.',
    'Use oportunidade e status para encontrar versões em preparação ou aprovadas.',
  ),
  moduleTour(
    'proposals',
    'Propostas',
    'Clientes e negócios',
    '/app/proposals',
    'Envio, validade, decisão e histórico comercial.',
    'Propostas consolidam escopo, preço e condições apresentadas ao cliente.',
    'Abra uma proposta para editar rascunho, baixar documento, enviar e registrar aceite ou rejeição.',
    'Status, validade, total, responsável e histórico mostram andamento e conversão comercial.',
    'Combine busca, status, oportunidade, responsável, datas e valores para acompanhar o fechamento.',
  ),
  moduleTour(
    'service-catalog',
    'Catálogo de serviços',
    'Catálogo e configuração',
    '/app/service-catalog',
    'Serviços reutilizáveis para estimativas e propostas.',
    'O catálogo padroniza ofertas que podem ser reaproveitadas nos fluxos comerciais.',
    'Cadastre código, categoria, unidade, tags e descrição para reduzir digitação e manter consistência.',
    'Categorias e tags facilitam localizar ofertas e entender como cada serviço é comercializado.',
    'Use busca, categoria e situação para encontrar itens ativos ou revisar o portfólio.',
  ),
  moduleTour(
    'labor-roles',
    'Papéis de trabalho',
    'Catálogo e configuração',
    '/app/labor-roles',
    'Base de mão de obra usada na composição de custos.',
    'Papéis representam perfis técnicos ou comerciais usados nas estimativas.',
    'Cadastre nome, nível e descrição; depois associe preços vigentes na Tabela de preços.',
    'A combinação de papel e nível deixa custos, snapshots e ofertas mais previsíveis.',
    'Busque por nome, nível ou situação para manter a base ativa e sem duplicidades.',
  ),
  moduleTour(
    'rate-card',
    'Tabela de preços',
    'Catálogo e configuração',
    '/app/rate-card',
    'Preço por papel, moeda e período de vigência.',
    'A Tabela de preços define a taxa usada para calcular estimativas em uma data.',
    'Crie vigências sem sobreposição e consulte qual valor será aplicado a cada papel.',
    'Status vigente, futuro ou encerrado ajuda a auditar o preço usado nos snapshots comerciais.',
    'Filtre papel, moeda, data de referência e status para validar rapidamente uma composição.',
  ),
  moduleTour(
    'users',
    'Usuários e papéis',
    'Administração',
    '/app/users',
    'Acessos, perfis, status e ciclo de vida de usuários.',
    'Esta área controla quem acessa o CRM e quais permissões cada pessoa recebe.',
    'Convide pessoas, ajuste papéis, acompanhe o acesso efetivo e reemita acesso quando necessário. Nenhuma senha é escolhida por aqui.',
    'Papéis e status permitem revisar segurança, segregação de funções e acessos ativos.',
    'Use nome, e-mail, papel e situação para auditar ou localizar uma conta administrativa.',
    { roles: ADMIN },
  ),
  moduleTour(
    'reference-catalogs',
    'Referências comerciais',
    'Catálogo e configuração',
    '/app/reference-catalogs',
    'Origens, motivos, categorias e etapas em uma tela só.',
    'Estas listas são o que o CRM oferece para escolher: de onde o negócio veio, por que ele foi perdido, por que um lead não qualificou, como a oportunidade é classificada e por quais etapas o funil passa.',
    'Cadastre e edite pelo painel lateral, inative o que não deve mais ser oferecido e reordene as etapas para desenhar o funil. Excluir existe apenas para o cadastro criado por engano.',
    'Inativar preserva o histórico: um motivo inativo continua explicando as perdas antigas. Excluir só passa quando nada aponta para o registro, e a recusa diz o que prende.',
    'Use a busca e o filtro de situação para revisar o que está sendo oferecido hoje e o que ficou apenas como histórico.',
    {
      roles: COMMERCIAL_MANAGERS,
      // As rotas antigas continuam existindo como redirecionamento; o tour precisa
      // reconhecê-las para não sumir de quem chegou por um link salvo.
      routePrefixes: [
        '/app/reference-catalogs',
        '/app/opportunity-stages',
        '/app/opportunity-categories',
      ],
    },
  ),
  moduleTour(
    'audit-logs',
    'Logs de auditoria',
    'Administração',
    '/app/audit-logs',
    'Rastreabilidade técnica e operacional de ações sensíveis.',
    'A auditoria registra quem executou uma ação, quando, em qual entidade e com qual contexto.',
    'Abra um evento para investigar request, rastreamento e valores anteriores ou novos.',
    'Os registros apoiam diagnóstico, segurança, compliance e reconstrução de mudanças.',
    'Filtre período, ator, entidade, identificador e ação para reduzir o universo da investigação.',
    { roles: AUDIT_READERS },
  ),
  moduleTour(
    'lgpd',
    'LGPD',
    'Administração',
    '/app/lgpd',
    'Exportação, anonimização e políticas de retenção.',
    'Esta área reúne operações administrativas sobre dados pessoais e sua retenção.',
    'Exporte dados de um titular, prepare anonimização com confirmação forte e consulte políticas vigentes.',
    'A tela informa escopo, fonte e prazo para apoiar decisões com base legal e rastreabilidade.',
    'Informe o titular e selecione somente o escopo necessário; operações de anonimização podem ser irreversíveis.',
    {
      roles: ADMIN,
      routePrefixes: ['/app/lgpd'],
    },
  ),
  moduleTour(
    'notifications',
    'Notificações',
    'Conta',
    '/app/notifications',
    'Alertas e lembretes para agir no momento certo.',
    'Notificações reúnem eventos que merecem sua atenção no CRM.',
    'Abra o contexto relacionado e marque o aviso como lido quando a ação estiver encaminhada.',
    'O estado lido ou não lido ajuda a separar novidade de itens já revisados.',
    'Use a lista para acompanhar alertas além do resumo disponível no header.',
  ),
  moduleTour(
    'settings',
    'Configurações',
    'Conta',
    '/app/settings',
    'Preferências pessoais e atalhos administrativos.',
    'Configurações centraliza preferências disponíveis para sua conta e acessos permitidos pelo papel.',
    'Ajuste localização e datas, acesse notificações ou navegue para áreas administrativas autorizadas.',
    'As preferências controlam como horários e datas são apresentados no seu navegador.',
    'Revise esta área ao trocar de fuso ou quando precisar localizar uma configuração do CRM.',
  ),
  moduleTour(
    'profile',
    'Meu perfil',
    'Conta',
    '/app/profile',
    'Dados da conta, atividade, segurança e preferências.',
    'Seu perfil resume como você aparece no CRM e quais papéis de acesso possui.',
    'Use as abas para consultar conta, atividade, segurança, preferências e atalhos pessoais.',
    'Papéis, status e sessão ajudam a entender permissões e contexto de segurança.',
    'Consulte as preferências para ajustar sua experiência e os atalhos para retomar o trabalho.',
  ),
];

export function findTutorialById(id: string): TutorialDefinition | undefined {
  return TUTORIALS.find((tutorial) => tutorial.id === id);
}

export function findTutorialForRoute(url: string): TutorialDefinition | undefined {
  const path = url.split('?')[0].split('#')[0];
  return TUTORIALS.filter((tutorial) => tutorial.id !== 'onboarding' && tutorial.routePrefixes)
    .sort(
      (left, right) =>
        Math.max(...(right.routePrefixes ?? []).map((prefix) => prefix.length)) -
        Math.max(...(left.routePrefixes ?? []).map((prefix) => prefix.length)),
    )
    .find((tutorial) => tutorial.routePrefixes?.some((prefix) => path.startsWith(prefix)));
}
