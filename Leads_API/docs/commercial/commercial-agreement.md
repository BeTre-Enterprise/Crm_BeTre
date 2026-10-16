# Acordo comercial

> A condição aceita, congelada (Leads_API#66). Implementação em
> `Domain/CommercialAgreements/`; invariantes em
> `tests/BeTre.Leads.Tests/Proposals/CommercialAgreementDomainTests.cs`.

## O que "negócio ganho" não respondia

Marcar a proposta como aceita e a oportunidade como ganha registra **que** fechou. Não registra
**o que** fechou.

Depois do aceite, tudo em volta continua se movendo: a oportunidade segue editável — valor,
dono, contato, etapa —, o catálogo muda de nome e de preço, o papel de trabalho é renomeado, a
empresa é renomeada, e a própria proposta pode sair das listas. Seis meses depois, a pergunta
*"quais eram exatamente as condições?"* só tinha uma resposta confiável: abrir o PDF arquivado e
ler.

`CommercialAgreement` é essa resposta em forma de dado.

## Nada aqui é recalculado

Não existe `Update` no domínio, e a ausência é a regra — não uma lacuna a preencher depois. Um
teste verifica isso diretamente: o único método público de escrita do aggregate é
`AttachLegalDocument`. Se alguém adicionar um segundo amanhã, o teste cai e a conversa acontece
antes do merge.

Todos os nomes vêm copiados: empresa, responsável, contatos envolvidos, código e nome do item de
catálogo. Nenhum é resolvido na leitura. É por isso que o acordo responde a mesma coisa hoje e
daqui a um ano.

| Congelado no aceite | Por quê |
| --- | --- |
| Versão aceita + identidade da linhagem | "Qual das três rodadas foi aceita" e "de qual negociação ela faz parte" (#61) |
| Empresa e responsável, **por nome** | O registro pode ser renomeado; o acordo não |
| Envolvidos com nome e papel | O contato pode sair da empresa; "quem aprovou isto" continua com resposta (#43) |
| Itens com natureza, recorrência e contrapartida | Somar tudo num número só apagaria a diferença que a #62 modelou |
| Moeda, custo, markup, desconto, ajuste, preço final | A composição, e não só o total |
| Validade, observações, data e método do aceite | O contexto que explica o número |

## Renegociação não edita o acordo

Mudança comercial posterior é **versão nova de proposta**, e um acordo novo sai dela. Um `UPDATE`
neste registro reescreveria o passado sem deixar rastro — que é exatamente o que ele existe para
impedir.

`AttachLegalDocument` é a única exceção, e ela não altera termo nenhum: apontar para o PDF
assinado é registrar que ele existe. Re-anexar o mesmo documento é inofensivo (retry não é uma
segunda decisão, e a data continua sendo a da primeira); **trocar** por outro é recusado.

O anexo precisa pertencer à oportunidade ou à proposta deste acordo. Sem essa checagem, o id que
vem do cliente permitiria apontar o acordo para o documento de outro negócio — um IDOR de
escrita.

## O retry não cria dois acordos

Duplo clique e retry de rede batem no mesmo endpoint, e dois acordos para o mesmo fechamento
fariam o relatório contar a venda duas vezes.

São duas garantias, e as duas são necessárias:

- a **checagem no serviço** resolve o caso comum, em que a segunda requisição chega depois da
  primeira ter gravado;
- o **índice único** `UX_CommercialAgreements_ProposalId` resolve o simultâneo, em que as duas
  passam pela checagem no mesmo instante. Só o banco sabe responder essa.

O acordo nasce **dentro da transação do aceite**. Fora dela existiria a janela em que a proposta
já está aceita e a condição fechada ainda não foi congelada — e é nessa janela que uma falha
deixaria um negócio ganho sem registro do que se ganhou.

## O que ele não é

**Não é contrato jurídico.** `LegalDocumentAttachmentId` é um ponteiro para o contrato assinado
quando ele existir; não há vigência, renovação, aditivo nem gestão contratual.

**Não é módulo financeiro.** Métricas comerciais podem ler daqui; fatura não sai daqui. O
recorrente é exposto **por ciclo** (`recurringTotalPerCycle`), e não multiplicado por um prazo:
somar os ciclos de um contrato indeterminado produziria um número sem significado.

## Aceites anteriores à CRM062

Não houve backfill, e a ausência é deliberada.

Reconstituir um acordo de um aceite antigo exigiria ler os catálogos, a oportunidade e os
contatos como eles estão **hoje** — que é precisamente o que este registro existe para não
fazer. O resultado pareceria uma testemunha do fechamento sem ter estado lá.

Os aceites anteriores continuam documentados onde sempre estiveram: no PDF arquivado, na
timeline e no AuditLog. `GET /opportunities/{id}/commercial-agreement` responde `404` para eles,
e esse `404` é honesto: o acordo congelado não existe, e inventá-lo seria pior.
