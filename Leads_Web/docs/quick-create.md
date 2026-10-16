# Criação rápida

Uma gaveta que cria empresa, contato, atividade e oportunidade sem tirar a pessoa da tela em
que ela estava.

## O que entra na gaveta, e o que fica na página

| Entidade | Onde | Por quê |
| --- | --- | --- |
| Empresa | gaveta (nome, CNPJ, responsável) | o resto — site, setor, porte, notas — não é o que segura o cadastro |
| Contato | gaveta (empresa, nome, e-mail, telefone) | quase sempre nasce a partir de uma empresa já aberta |
| Atividade | gaveta (tipo, assunto, vencimento) | o vínculo é o valor: "ligar amanhã" só ajuda se ficar no negócio certo |
| Oportunidade | gaveta (título, empresa, etapa, valor) | o mínimo que a API exige, mais a primeira pergunta que alguém faz |
| **Lead** | página | tem consentimento, versão de consentimento e trilha de origem; criar um lead à mão é a exceção, e é a exceção que precisa da trilha completa |
| **Conversão de lead** | assistente próprio | decide o que vira empresa, contato e oportunidade de uma vez |

O que a gaveta não desenha vai vazio no payload — exatamente como iria se a pessoa pulasse os
campos na página completa. Vazio e ausente são coisas diferentes para a API, e o construtor de
payload é o mesmo dos dois lados justamente para não haver duas respostas sobre qual é qual.

## Uma definição de formulário por entidade

`features/<entidade>/forms/<entidade>-form.ts` exporta o `FormGroup` e o construtor de payload.
A página completa e a gaveta usam os dois.

Não é economia de linhas: é a única forma de a validação não divergir. Se a gaveta tivesse os
próprios controles, teria os próprios validadores — e no dia em que o CNPJ ganhasse uma regra,
uma das duas portas continuaria aceitando o inválido. O mesmo vale para a divisão dos e-mails
adicionais do contato, para a conversão de fuso da atividade e para a probabilidade da
oportunidade, que a tela mostra em 0–100 e a API guarda em 0–1.

## Contexto

Quem está na página de uma empresa e pede "novo contato" já respondeu "qual empresa". A gaveta
**esconde** o seletor nesse caso, em vez de pré-preenchê-lo: um campo preenchido e destravado
convida a trocar a empresa sem querer, e o contato nasce pendurado no lugar errado.

O contexto morre ao fechar. Reaproveitá-lo penduraria o próximo registro na empresa de uma tela
que a pessoa já deixou.

## Duplicidade

Empresa e contato rodam o mesmo preflight das páginas completas. Sem ele, a gaveta seria a
porta mais rápida para criar a segunda "ONIUM Engenharia" — e a facilidade viraria o problema.

## Depois de salvar

A pessoa escolhe: **abrir agora** ou **continuar onde estava**. Navegar sozinho desfaria o
trabalho de quem abriu a gaveta justamente para não sair de onde estava.

A rota do registro novo vem do formulário que o criou, não de um mapa `tipo → rota`. Um mapa
central seria mais um lugar para a rota divergir do roteador — foi assim que a busca global
acumulou três rotas mortas.

## O botão `Criar`

Era um link fixo para `/app/leads/new` rotulado "Criar": prometia criar qualquer coisa, criava
exatamente uma, e prometia para quem não tem `leads.write` — que clicava e caía em
`/forbidden`, o que parece sistema quebrado e não uma permissão que a pessoa nunca teve.

Agora lista o que **esta** sessão pode criar, pelas mesmas capabilities que os guards das
páginas exigem. Com uma opção só, o botão vai direto para ela; com nenhuma, o botão não existe.

## Sobreposição

A gaveta usa `OverlayHost` — foco entra, não escapa, e volta para quem abriu; `Escape` fecha.
Abaixo de 640px ela ocupa a tela inteira. Está atrás de um `@defer`: só existe depois que
alguém pede para criar.
