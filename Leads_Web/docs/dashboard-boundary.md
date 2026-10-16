# Painel × Minha operação

Duas perguntas, duas telas:

| Tela                                | Pergunta                        | Escopo                                        |
| ----------------------------------- | ------------------------------- | --------------------------------------------- |
| **Painel** (`/app/dashboard`)       | Como está a operação comercial? | a equipe, filtrável por período e responsável |
| **Minha operação** (`/app/my-work`) | O que eu preciso fazer agora?   | eu                                            |

## O que estava errado

O Painel tinha `Modo clean` e `Modo completo`, e dentro do completo uma aba chamada
**`Minha operação`** — o mesmo nome de um destino do menu, respondendo outra coisa (a aba
mostrava a equipe; a página mostra o meu trabalho). Duas portas para o mesmo nome, discordando.

E os três recortes eram subconjuntos aninhados da mesma lista:

```
cleanFocusItems (3)  ⊂  mainKpis (4)  ⊂  allKpis (11)
```

Nenhum tinha pergunta própria — só quantidade. E o padrão era o menor: **por padrão o Painel
abria escondendo os indicadores**, mostrando três números da equipe, e "como está a operação
comercial" só era respondido por quem descobrisse o botão.

Os três números do `Modo clean` — leads para triagem, atividades de hoje, propostas aguardando
— são exatamente "o que eu preciso fazer agora". Ou seja: o `Modo clean` era uma cópia pior de
`Minha operação`, dentro do Painel e no escopo errado.

## A decisão

**Remover os modos e a aba.** Não por preferência estética: pela ausência de pergunta própria e
pela sobreposição de nome com a página vizinha.

O Painel passa a ter uma visão só, com o conteúdo executivo completo: indicadores, prioridades,
filtros, pipeline por etapa, distribuições e atalhos.

### Nada some sem destino

| O que era do `Modo clean`                 | Onde está agora                                                                   |
| ----------------------------------------- | --------------------------------------------------------------------------------- |
| Leads para qualificar                     | Painel (indicador da equipe) e **Minha operação** ("Leads pendentes", meu escopo) |
| Atividades hoje                           | Painel e **Minha operação** ("Atividades hoje", com "atrasadas" e "próximas")     |
| Propostas aguardando                      | Painel e **Minha operação** ("Propostas enviadas")                                |
| "Abrir trabalho recente" (lista de links) | o menu, reorganizado por frequência de uso                                        |
| Prioridades, filtros, funil, atalhos      | mantidos, agora na visão única                                                    |

`Minha operação` já trazia todos eles no escopo certo — o da pessoa — antes desta mudança.

### Um defeito que a comparação expôs

As duas listas de KPI discordavam sobre o filtro do mesmo número: `status=Created` numa,
`status=New` na outra. `New` **não é um status de lead** — o enum é `Created`, `Emailed`,
`Processed`, `Discarded`; `New` era só o rótulo de tela. Os cartões de "Novos leads" e "Leads
pendentes" levavam a uma listagem filtrada por um valor inexistente: zero resultados, sem erro
nenhum. Corrigido, com teste.

É o sintoma esperado de manter dois recortes da mesma coisa: eles divergem, e a divergência não
aparece como erro.

## Impacto em preferências e onboarding

A preferência `betre:dashboard-view-mode:<usuário>` deixa de ser lida. Ela fica órfã no
`localStorage` de quem já a tinha, sem efeito — nenhum código a consulta, e limpá-la exigiria um
passo de migração para um valor que não decide mais nada.

O tour do Painel não mencionava os modos, então nenhum passo ficou órfão (`npm run tours:check`
confirma).

## Fora de escopo

O redesenho do Painel executivo é a Issue #38. Esta decidiu a fronteira e removeu a
concorrência entre as duas telas; ela não define o conteúdo final.
