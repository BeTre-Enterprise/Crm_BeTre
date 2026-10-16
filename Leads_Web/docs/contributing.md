# Guia de contribuicao

## Comecar

```powershell
git checkout main
git pull --ff-only origin main
npm install
npm start
```

Confirme `src/environments/environment.development.ts` apontando para o backend local.

## Branches

Use o prefixo conforme tipo da issue:

```text
feat/fe-0xx-descricao-curta
fix/fe-0xx-descricao-curta
chore/fe-0xx-descricao-curta
docs/fe-0xx-descricao-curta
test/fe-0xx-descricao-curta
```

Exemplo:

```text
docs/fe-030-frontend-operational-documentation
```

## Commits

Use Conventional Commits simples:

```text
feat(frontend): add contacts management module
fix(frontend): map API validation errors in lead form
docs(frontend): add operational documentation and contribution guides
test(frontend): add e2e coverage for critical commercial flows
chore(frontend): add ci pipeline and continuous quality checks
```

## Como adicionar feature

1. Crie/atualize rota lazy-loaded em `src/app/app.routes.ts` ou rota da feature.
2. Coloque paginas, componentes, services e models em `src/app/features/<feature>`.
3. Use services da feature para chamar o cliente HTTP.
4. Use componentes shared para header, filtros, tabelas, estados, dialogs e badges.
5. Proteja rotas com `authGuard` e `capabilityGuard`, declarando `data.capabilities`.
6. Atualize docs da feature quando criar fluxo novo.

## Quando criar shared component

Crie em `shared` quando:

- o componente sera usado por duas ou mais features;
- ele representa padrao de produto, como tabela, estado, dialog, badge ou valor;
- ele nao precisa conhecer regra de dominio especifica.

Mantenha dentro da feature quando o componente so faz sentido naquele dominio.

## Checklist antes do PR

- [ ] Issue atendida.
- [ ] UX consistente com o design system.
- [ ] Sem inputs de GUID para usuario/company/contact/stage quando houver seletor.
- [ ] Loading, empty e error tratados.
- [ ] Formulario mostra erro por campo quando a API retorna validacao.
- [ ] RBAC aplicado na rota e na UI.
- [ ] Query params preservam filtros relevantes.
- [ ] Serviço e modelo em `src/app/core/api/generated` acompanharam a mudança de endpoint.
- [ ] `npm run capabilities:check` passou quando houve decisao de permissao na interface.
- [ ] `npm run lint` passou.
- [ ] `npm test -- --watch=false` passou.
- [ ] `npm run build` passou.
- [ ] E2E rodado quando o fluxo critico foi alterado.
- [ ] Docs atualizadas quando comportamento, comando ou arquitetura mudou.

## PR

O PR deve conter:

- resumo objetivo;
- issue relacionada;
- comandos executados;
- decisoes relevantes de arquitetura/UX;
- prints apenas quando ajudarem a revisar visual ou fluxo.

Padrao de titulo:

```text
FE-030 - Documentacao operacional do frontend
```

## Revisao

Revise primeiro riscos funcionais:

- fluxo quebra?
- role errada ve acao sensivel?
- API real retorna erro tratado?
- dado relacionado aparece por dropdown e nao por GUID?
- estado vazio/erro fica compreensivel?

Depois revise polimento visual.
