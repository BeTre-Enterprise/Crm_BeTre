# Datas importantes

Aniversário de uma pessoa, fundação de uma empresa, início do relacionamento. As datas que a
operação comercial usa para lembrar de alguém.

## A data não autoriza comunicação

Saber que hoje é o aniversário de alguém é uma coisa; poder escrever para essa pessoa é outra.
Quem responde a segunda são as **preferências de comunicação** — não este registro.

Guardar a data e depois tratá-la como permissão é o jeito mais comum de uma base virar spam com
aparência de gentileza. Por isso este módulo não envia nada e não tem opinião sobre envio.

## O ano é opcional, e isso é a regra

Cumprimentar alguém no aniversário exige **dia e mês**. A idade da pessoa não entra na conta.

Guardar o ano "porque o formulário tinha o campo" é coletar dado pessoal sem finalidade —
exatamente o que a minimização proíbe. Quem tem finalidade real para o ano (um contrato que
depende de idade, por exemplo) informa e justifica.

O CRM também **não infere** aniversário a partir de dado que ninguém forneceu para essa
finalidade. A migração não faz backfill nenhum, e um teste prende isso.

## 29 de fevereiro

Quem nasceu num 29/02 existe, e recusar a data obrigaria a pessoa a mentir a própria. Então:

- **sem ano**, `29/02` é válido — o calendário de referência é um ano bissexto;
- **com ano**, é validado contra o ano informado: `29/02/2025` não existe, e cadastrá-lo
  esconderia um erro de digitação;
- a **próxima ocorrência** em ano comum cai em **28/02**, não em 1º de março. Adiar atrasaria o
  cumprimento justamente para quem já tem a data mais incomum do calendário.

A próxima ocorrência é resolvida **pelo servidor**. Deixar a tela calcular faria cada consumidor
repetir essa regra, e bastaria um esquecer para alguém receber o cumprimento no dia errado — ou
não receber.

## Um dono, explícito

Ou um contato, ou uma empresa. Nunca os dois, nunca nenhum — e a regra é do **banco**
(`CK_ImportantDates_OneOwner`), não só do agregado. Um par `EntityType`/`EntityId` solto
aceitaria o id de qualquer tabela, e o banco não teria como recusar: a integridade viraria
responsabilidade de quem lembrasse dela.

Os tipos também respeitam o dono: empresa não faz aniversário de nascimento, e pessoa não faz
aniversário de fundação. Aceitar `PersonBirthday` numa empresa faria a exportação LGPD devolver
a data de fundação de um cliente como se fosse dado de uma pessoa.

## LGPD

| Dado | Export | Anonimização |
| --- | --- | --- |
| Data de um **contato** | entra | apagada junto com o contato |
| Data de uma **empresa** | não entra | preservada |

Empresa não é titular de dado pessoal. Apagar a fundação dela seria destruir dado comercial em
nome de uma proteção que não se aplica.

Na anonimização a **linha permanece**, sem conteúdo: o registro de que houve um pedido de
anonimização é ele próprio parte da trilha. O que sai é o dado — dia, mês, ano — e a origem,
que costuma dizer quem informou.

A política de retenção declara `ImportantDate / PersonalDate` com ação `AnonymizedWithContact`:
a data segue o prazo do contato, porque é dele. Prazo próprio permitiria anonimizar o contato e
deixar o aniversário para trás, e ele voltaria numa consulta depois do pedido.

## Desativar não é apagar

Data que deixou de valer fica **inativa** e continua na lista. Apagar apagaria também o registro
de que alguém um dia informou aquilo, e a próxima pessoa perguntaria de novo.

Para apagar de verdade existe a anonimização LGPD — que é outro pedido, com outra trilha.

## `Other` e o rótulo

`Other` é o único tipo que aceita rótulo, e o exige. Rótulo em tipo conhecido seria um segundo
nome para a mesma coisa, e o relatório passaria a agrupar por dois campos que discordam.

O catálogo de tipos é fechado pelo mesmo motivo: texto livre viraria uma coluna com
"aniversario", "Aniversario", "niver" e "data de nascimento" — quatro nomes para a mesma coisa,
e nenhum relatório conseguindo agrupar.

## Rotas

As datas vivem sob o dono: `/api/v1/contacts/{id}/important-dates` e
`/api/v1/companies/{id}/important-dates`. A permissão vem do dono junto com a rota — ler as
datas de um contato exige `contacts.read`, e não uma capability nova que alguém teria de lembrar
de conceder.

## Fora de escopo

Calendário corporativo e automação de envio. Este módulo guarda a data; o que se faz com ela é
outra Issue, e ela depende das preferências de comunicação.
