# Templates de comunicação

Uma mensagem reutilizável de relacionamento: aniversário da pessoa, aniversário da empresa,
follow-up. O que este documento explica são as quatro decisões que moldam o modelo, porque
cada uma delas recusa alguma coisa que parece conveniente.

## Identidade e conteúdo são coisas separadas

O template guarda **identidade** — código, nome, canal, finalidade, ativo ou não. O
**conteúdo** mora nas revisões.

A separação existe porque as duas mudam por motivos diferentes e em ritmos diferentes.
Trocar uma palavra do texto não deveria mexer no código que as automações referenciam, e
desativar o template não deveria apagar o texto que já foi enviado.

O `Code` é único e **não muda** depois de criado. As automações apontam para ele; renomeá-lo
quebraria a referência em silêncio, e o sintoma apareceria como "a mensagem de aniversário
parou de sair".

## Editar cria uma revisão; a anterior fica

`CommunicationTemplateRevision` não tem um só método de escrita depois do construtor, e há um
teste que falha se alguém acrescentar um.

Essa imutabilidade é o que faz o histórico de envio valer alguma coisa. Um envio guarda o
número da revisão que usou. Se a revisão pudesse ser editada, *"o que foi enviado em maio"*
mudaria toda vez que alguém corrigisse uma vírgula — e a pergunta deixaria de ter resposta.

## O template não é uma linguagem

A sintaxe é `{{ nome }}` e só isso. Não há condicional, laço, chamada de função nem acesso a
propriedade encadeada.

Não é falta de tempo. Cada uma dessas coisas é uma linguagem, e uma linguagem dentro de um
campo de texto é um interpretador que alguém vai acabar alimentando com dado de fora. O que o
template pode fazer é exatamente uma coisa: trocar um nome por um valor.

Três regras sustentam isso:

1. **As variáveis são declaradas, não inferidas.** Inferir do texto faria de qualquer erro de
   digitação uma variável nova e válida: `{{ nmoe }}` passaria, renderizaria vazio, e o e-mail
   sairia dizendo "Olá ,". Variável citada e não declarada **recusa a gravação**.
2. **O valor não é reinterpretado.** Um valor que contenha `{{ outra }}` fica literalmente
   assim no resultado. Sem isso, um nome de empresa bem escolhido conseguiria injetar uma
   variável que o template não declarou.
3. **Nome de variável tem formato fechado** — letra, dígito e ponto. Nada que se pareça com
   uma expressão.

## Variável faltando bloqueia o envio

`TemplateRenderer.Render` recusa quando falta valor para uma variável que o texto usa, e
recusa também quando chegam valores para variáveis que o template não declarou.

A alternativa óbvia — trocar por vazio e mandar assim mesmo — produz *"Feliz aniversário, !"*
na caixa de entrada de um cliente. Um envio errado não pode ser desfeito.

| Falha | Quando | O que a tela mostra |
| --- | --- | --- |
| `MissingVariable` | falta valor para uma variável usada | a lista do que falta |
| `UnknownVariable` | vieram valores que o template não declara | sinal de que quem chamou acha que está usando outro template |

## O corpo é texto; HTML acontece num lugar só

O corpo e o assunto são **texto puro**. Não há editor visual, não há tag permitida.

`TemplateRenderer.ToSafeHtml` é o único ponto em que texto de template vira HTML: escapa tudo
e converte quebra de linha em `<br>`. Não há sanitizador porque não há nada para sanitizar —
nenhuma marcação sobrevive à codificação.

Isso resolve dois casos com a mesma linha. O primeiro é o `<b>` que alguém escreveu no
template querendo negrito: sai como texto, e permitir "só negrito" abriria a porta para
decidir o que mais permitir. O segundo é o valor da variável, que vem de dado cadastrado por
gente — um contato chamado `<script>alert(1)</script>` é um cadastro de teste plausível, e um
cadastro malicioso é igualmente plausível.

## Nasce inativo

Entre escrever o texto e conferir o preview existe um intervalo, e nesse intervalo um
scheduler não deveria encontrar o template pronto para usar. Ativar é um segundo ato, com o
texto já na frente de quem decide.

Desativar tira de circulação sem apagar: automação nova não encontra template inativo, e envio
antigo continua apontando para a revisão que usou.

## O preview não lê dado real

`POST /api/v1/communication-templates/{id}/preview` renderiza com os valores enviados **no
corpo do pedido**. Um preview que fosse buscar "um contato qualquer" para ficar mais parecido
seria um caminho de leitura de PII sem finalidade, aberto para todo perfil que possa ler
template.

Falta de variável volta `200` com a lista do que faltou, e não `400`. "Faltou o nome do
contato" é o **resultado útil** do preview; um erro genérico de formulário esconderia
exatamente a informação que quem escreve o template precisa ver antes de ativar.

## A finalidade é a mesma das preferências

`Purpose` é o `CommunicationPurpose` de
[`communication-preferences.md`](communication-preferences.md), de propósito.

Um vocabulário próprio aqui — "marketing", "aviso", "comunicado" — obrigaria a traduzir para o
vocabulário do opt-out na hora de decidir se pode enviar, e toda tradução entre duas listas que
evoluem separadamente acaba errando. Um teste falha se um segundo enum de finalidade aparecer
no módulo.

Quem decide se a mensagem pode sair continua sendo `CommunicationGate`. O template diz **o que**
dizer; ele não decide para quem.

## Quem pode o quê

| Capability | Admin | Gestor | Comercial | Leitura |
| --- | :---: | :---: | :---: | :---: |
| `communication-templates.read` | sim | sim | sim | sim |
| `communication-templates.write` | sim | sim | — | — |

Leitura é ampla de propósito: quem fala com o cliente precisa saber o que o sistema manda em
nome dele, e descobrir isso pela caixa de entrada do cliente é tarde demais. Escrita é estreita
pelo motivo oposto: um template ativo dispara para muita gente sem ninguém reler antes.

O gestor escreve porque a mensagem de relacionamento é decisão comercial. Fazer o Admin ser o
gargalo de cada ajuste de texto empurraria o time para mandar tudo à mão — que é o caminho sem
opt-out, sem histórico e sem template.

## Auditoria

`CommunicationTemplateChanged` registra **que** mudou e para qual revisão — nunca o texto. O
texto de cada revisão já está guardado, imutável, na própria revisão; duplicá-lo na auditoria
só criaria uma segunda cópia para manter em dia.

## Fora de escopo

Editor visual, campanhas, segmentação, A/B testing e IA não entram. O que existe aqui é o
suficiente para as automações determinísticas de relacionamento, e nada além.
