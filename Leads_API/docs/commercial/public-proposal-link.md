# Link público da proposta

> Como o cliente vê e decide uma versão sem entrar no CRM (Leads_API#67). Implementação em
> `Domain/Proposals/Sharing/` e `Application/Modules/Proposals/Sharing/`.

## A única superfície anônima que lê dado comercial

Todo o resto da API exige token de usuário e capability. Aqui não há usuário: quem abre o link é
uma pessoa fora da empresa, e o único guarda é o endereço ser impossível de adivinhar.

Isso muda o que precisa ser verdade. Não basta a rota funcionar — ela precisa **não vazar**, e
precisa continuar não vazando quando alguém tentar de propósito.

## O token

32 bytes de `RandomNumberGenerator`, em base64url. Não é `Guid.NewGuid()`: GUID é único, não
imprevisível, e imprevisibilidade é a única coisa que segura esta porta.

**O token não é guardado.** A tabela tem o SHA-256 dele, pelo mesmo motivo do refresh token: quem
ler a tabela — um dump, um backup, um log de consulta — não pode sair aceitando propostas em nome
de clientes. O token cru existe duas vezes: na resposta que o cria e no e-mail do cliente. Nem o
AuditLog o registra, porque gravá-lo lá desfaria o motivo de guardar só o hash.

Perder o endereço significa gerar outro — e gerar outro **fecha o anterior**. Dois endereços vivos
para a mesma versão são dois caminhos para revogar quando algo der errado, e alguém vai esquecer
de um.

## A mesma resposta para toda recusa

Token inválido, vencido, revogado, rascunho e proposta inexistente devolvem `404` **iguais**.

Distinguir seria dizer a quem está tentando qual palpite chegou mais perto: "expirado" confirma
que o token existiu, "não encontrado" diz que não. Uma sequência dessas respostas é uma lista de
tokens válidos, e é exatamente isso que separa um link público de um vazamento.

Um teste compara os dois corpos campo a campo — descontando o `requestId`, que é por requisição e
existe para o suporte.

## O que atravessa, e o que não

O payload público é montado campo a campo, e não pelo DTO interno. Não atravessam:

| Fora | Por quê |
| --- | --- |
| `totalCost`, `markupPercent`, `grossPrice` | Um documento comercial não mostra a margem de quem o enviou |
| `opportunityId`, `proposalId`, `ownerUserId` | Um endpoint público não distribui identificadores internos do CRM |
| Seções inativas | O que foi desligado não foi apresentado |

O que atravessa é o mínimo para ler e decidir: empresa, versão, situação, validade, itens na
ordem, condições e observações.

## O link aponta para uma versão

Se ele resolvesse *"a proposta atual do negócio"*, abrir o mesmo endereço em maio e em junho
mostraria documentos diferentes — e o aceite de junho ficaria registrado contra o que o cliente
leu em maio. O link é da versão, e a versão é imutável desde a #60.

Rascunho não se compartilha: o documento ainda está sendo montado, e um link para ele faria o
cliente ler uma versão que ninguém decidiu apresentar. A regra vale na criação **e** na leitura.

## A decisão

**Identificação declarada, não verificada.** Isto não é assinatura eletrônica, e o escopo da
Issue exclui ICP-Brasil e assinatura avançada. O nome e o e-mail servem para a conversa comercial
seguinte — "foi o Fulano de compras que aprovou" — e o documento jurídico, quando existir, entra
pelo acordo comercial (#66).

**Repetir devolve a primeira decisão.** Duplo clique, retry de rede e o cliente voltando na aba
aberta são o caminho normal, não a exceção; responder com erro nessa hora assusta quem acabou de
aprovar. A resposta é a mesma da primeira vez, e nada é reprocessado — nem o acordo, que já era
idempotente pela #66.

**A porta pública não é mais permissiva que a interna.** É o mesmo `Proposal.Accept` e o mesmo
`Proposal.Reject` do domínio: proposta vencida, já decidida ou de um negócio já fechado é recusada
aqui pela mesma regra que a recusa lá dentro.

No aceite, `CommercialAgreement` nasce com `AcceptanceMethod = PublicLink` e o contexto guarda
quem respondeu. `PublicLink` também virou canal de timeline — a pergunta *"quais negócios
fecharam pelo link, sem passar por uma ligação?"* é comercial, e só o canal responde.

## O que não é registrado, e por quê

A Issue pede registro de IP e user-agent *"apenas quando juridicamente ou operacionalmente
adequado e com retenção definida"*.

**Não há nem a exigência jurídica nem a política de retenção**, então não há as colunas. O que
torna a decisão atribuível é o nome e o e-mail declarados, mais data e versão — e isso já está
guardado. Adicionar identificadores de rede depois é mudança aditiva, e deve vir junto com a
retenção que a define.

Pelo mesmo motivo, as visualizações são **contagem e data**, e não um registro por acesso: saber
que o cliente abriu três vezes ontem é útil para quem vai ligar hoje; guardar cada visita seria
montar um histórico de navegação de uma pessoa que não é usuária do sistema.

Um teste de migration verifica que a tabela não tem coluna de IP nem de user-agent — porque a
próxima pessoa a mexer nela precisa encontrar a decisão, e não adicionar a coluna por parecer
útil.

## Rate limit

30 requisições por minuto por IP. O token continua imprevisível sem isso; o que o limite impede é
que a tentativa em massa saia de graça.

## Revogar não apaga

O link revogado continua na tabela, com a data e o motivo. É o que responde *"por que aquele
endereço parou de funcionar"* quando o cliente ligar perguntando.

Decidido **não** fecha o link: o cliente que acabou de aceitar costuma reabrir o endereço para
reler o que aprovou, e devolver "não encontrado" nessa hora é assustador exatamente no momento em
que a relação acabou de começar. O que fecha é revogar e vencer.
