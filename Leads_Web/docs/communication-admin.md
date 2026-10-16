# Administração de comunicação

Duas telas para uma pergunta só: **o que o sistema manda em nome da empresa?**

`/app/communication/templates` responde a metade do conteúdo; `/app/communication/automations`
responde a metade do disparo, e mostra o que já aconteceu.

## O que a interface deliberadamente não oferece

Não existe botão de **disparo manual**. Não é omissão: um "enviar agora" seria um caminho que
contorna o `canSend` do backend, e a única razão para alguém querer esse botão é justamente
mandar para quem o portão recusaria.

Não existe **editor visual** nem canvas de fluxo. O corpo é texto puro, e a regra tem tipo,
template e hora — nada de condição ou ramificação. Isso é decisão da API
([`communication-templates.md`](communication-templates.md) e
[`communication-automations.md`](communication-automations.md)); a tela apenas não inventa
controles para algo que o servidor não faz.

Não existe **escolha de finalidade** ao criar template. Toda automação de relacionamento exige
`CommercialRelationship`, e a API recusa a regra com template transacional. Oferecer a escolha
seria oferecer um caminho que termina em erro na tela seguinte.

E o aviso de que **as preferências do contato sempre prevalecem** aparece nas duas telas, no
topo. Ligar uma regra não é autorizar um envio: quem autoriza é o cadastro da pessoa.

## Templates

A lista separa **em uso** de **fora de circulação**, porque as duas respondem a perguntas
diferentes: a primeira é "o que estamos mandando", a segunda é "o que a gente mandava".

Quando não há nenhum template ativo, a tela diz isso com todas as letras — sem template ativo,
nenhuma automação tem o que enviar, e isso não pode ser silencioso.

O campo de assunto some no WhatsApp. Oferecê-lo criaria um dado que nunca sai em lugar nenhum.

### O editor mostra o que a automação sabe preencher

`contato.nome`, `contato.primeiroNome` e `empresa.nome`. Um template pode declarar outra
variável — a API aceita —, mas nesse caso a **regra não pode ser ligada**, e a tela avisa disso
no próprio editor.

Descobrir isso na ativação já é tarde: o texto já foi escrito.

### Salvar cria uma revisão

A anterior fica registrada nos envios que a usaram. É por isso que "o que a gente mandou em
maio" não muda quando o texto é corrigido em junho — e a lista de revisões anteriores está
atrás de uma revelação, para quem precisa conferir.

## O preview é a peça central, e não um extra

Um template só deveria ser ativado depois que alguém viu o que ele produz.

Três decisões sustentam isso:

- **Não é um envio**, e a tela diz. Nada sai dali.
- **Nenhum dado real é lido.** Os valores vão no corpo do pedido, e são fictícios. Um preview
  que buscasse "um contato qualquer" para ficar mais parecido seria um caminho de leitura de
  PII sem finalidade, aberto a todo perfil que lê template.
- **Os campos nascem vazios.** Preenchê-los com "Ana" faria o preview passar sempre, e é
  exatamente a variável esquecida que ele deve revelar.

Quando falta valor, a tela mostra **qual variável** faltou — não um erro genérico de
formulário. A API devolve isso como `200`, porque é o resultado útil do preview.

## Automações

A lista de regras e o painel de execução moram na mesma tela porque a pergunta que traz alguém
ali quase nunca é "quero criar uma regra": é **"isso está mandando o quê?"**.

O seletor de template só oferece os **ativos**: a API recusa ligar a regra com template
inativo. E quando o template de uma regra existente sai de circulação, o cartão da regra avisa.

Quando a API recusa ligar uma regra, a mensagem dela aparece inteira. A recusa é informação —
ela diz exatamente o que falta.

## "Não enviado" não é vermelho

`Skipped` aparece como **"Não enviado"**, em tom neutro, com o motivo em uma frase: _"A
preferência do contato não permite"_, _"Contato sem endereço para o canal"_, _"O template saiu
de circulação"_.

Pular é a decisão correta registrada. Um opt-out respeitado não é um incidente, e pintá-lo de
vermelho faria o painel parecer um problema todo dia — até o administrador parar de olhar, que
é quando o problema de verdade passa despercebido.

| Estado      | Tom     | O que significa                                                           |
| ----------- | ------- | ------------------------------------------------------------------------- |
| Enviado     | sucesso | a mensagem saiu                                                           |
| Falhou      | perigo  | não saiu, e o motivo está na coluna ao lado                               |
| Não enviado | neutro  | decisão correta registrada, quase sempre uma preferência sendo respeitada |
| Cancelado   | neutro  | estava pendente e deixou de valer antes de sair                           |
| Aguardando  | marca   | registrado, ainda não entregue                                            |

## Retry só quando a API declara seguro

O botão aparece quando o registro traz `canRetry`, e não quando a tela acha que faz sentido.

Um botão de retry que aparece quando o servidor recusaria é um botão que mente: quem clica
recebe um erro e conclui que o sistema está quebrado. A decisão é do backend — falha
transitória, dentro do limite de tentativas, nunca sobre envio entregue —, e a tela obedece.

## O histórico não mostra o que não tem

Nem texto da mensagem, nem endereço do contato. A API não os devolve, e a tela diz por quê: o
texto está na revisão do template, e o endereço na ficha da pessoa.

## Quem vê o quê

| Capability                        | O que libera                            |
| --------------------------------- | --------------------------------------- |
| `communication-templates.read`    | ver templates e o texto de cada revisão |
| `communication-templates.write`   | criar, revisar e ativar                 |
| `communication-automations.read`  | ver regras e histórico                  |
| `communication-automations.write` | ligar, desligar, ajustar e retentar     |

Quem só lê continua vendo o **conteúdo** dos templates: quem fala com o cliente precisa saber
o que sai em nome dele, e descobrir isso pela caixa de entrada do cliente é tarde demais.
