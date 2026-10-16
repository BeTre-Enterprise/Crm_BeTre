# Relacionamento: datas importantes e preferências de comunicação

O CRM sabia com quem falar e não sabia duas coisas ao lado disso: **quando** faz sentido
lembrar de alguém, e **o que** essa pessoa aceita receber. As duas moram juntas na aba
`Relacionamento` do contato porque a segunda é a pergunta seguinte da primeira — quem abre
para mandar uma felicitação precisa saber se pode mandar.

## Onde cada coisa aparece

| Tela                           | O que tem                                            | Por quê                                                                       |
| ------------------------------ | ---------------------------------------------------- | ----------------------------------------------------------------------------- |
| Contato → aba `Relacionamento` | datas pessoais + preferências por canal e finalidade | é a pessoa que recebe a mensagem                                              |
| Empresa → `Visão geral`        | datas da conta (fundação, início de relacionamento)  | fundação é cadastro, e uma aba inteira para um painel só obrigaria a procurar |

A empresa **não** tem preferências de comunicação. Quem recebe mensagem é uma pessoa, e o
estado dela mora no contato.

## O ano é opcional, e isso é o ponto

Cumprimentar alguém no aniversário exige dia e mês. A idade da pessoa não entra na conta.
O campo de ano existe para os casos em que há finalidade real, e o formulário diz isso —
pedir o ano "porque o campo está lá" é coletar dado pessoal sem motivo.

Fevereiro oferece 29 dias. Quem nasceu em 29/02 existe, e recusar a data seria a tela
dizendo que essa pessoa não faz aniversário. Qual dia vale nos anos comuns é conta do
servidor, que resolve `nextOccurrence` — a tela só não pode impedir o cadastro.

Trocar o mês depois de escolher o dia 31 não deixa um 31 de fevereiro para trás: o campo
de dia é corrigido para o último dia do mês novo.

## Silêncio não é permissão

O estado `Sem resposta` aparece com todas as letras, junto da frase "ninguém perguntou
ainda; não vale como autorização". A leitura natural de um campo vazio é "pode mandar", e é
exatamente essa leitura que transforma uma base de contatos em lista de disparo.

Os quatro estados, e o que cada um significa na tela:

| Estado    | Na tela         | O que quer dizer                                            |
| --------- | --------------- | ----------------------------------------------------------- |
| `Unknown` | Sem resposta    | ninguém perguntou; não autoriza nada de relacionamento      |
| `OptIn`   | Autorizado      | a pessoa autorizou, e há registro de quando e sob qual base |
| `OptOut`  | Pediu para sair | só sai o que ela mesma solicitar                            |
| `Blocked` | Bloqueado       | nada sai, nem resposta a pedido dela                        |

## A decisão não é recalculada no front

A tela mostra os estados registrados **e pergunta ao servidor**, para cada par de canal e
finalidade, se pode enviar e por quê (`GET .../communication-preferences/can-send`).

Reimplementar a regra aqui criaria uma segunda fonte de verdade, e a que o disparo real usa
é a do servidor. Quando as duas divergissem, a tela mostraria "pode enviar" para alguém que
o backend recusa — ou, pior, o contrário.

Por isso a resposta diz **por que** quando é não: "pediu para sair", "ninguém pediu
autorização ainda" e "o canal inteiro está bloqueado" pedem três ações diferentes de quem
opera.

## Canais são independentes

E-mail e WhatsApp têm estados próprios. Sair do e-mail não é sair do WhatsApp — são dois
pedidos diferentes, e tratá-los como um só ignora um deles.

Dentro de cada canal, a primeira linha é o **canal inteiro** (`purpose` nulo na API) e vale
para tudo que sairia por ali. Abaixo dela, uma linha por finalidade.

## O que cada perfil vê

| Informação                         | Capability        | Por quê                                                                                    |
| ---------------------------------- | ----------------- | ------------------------------------------------------------------------------------------ |
| estados, quando mudaram, histórico | `contacts.read`   | é história comercial: quem cuida da carteira precisa saber que a pessoa pediu para sair    |
| registrar/alterar preferência      | `contacts.write`  | mesma capability que a API exige no `PUT`                                                  |
| base legal e evidência             | `lgpd.read`       | metadado de conformidade, não informação comercial                                         |
| cadastrar data de contato          | `contacts.write`  | mesma capability do `POST` da API                                                          |
| cadastrar data de empresa          | `companies.write` | mesma capability do `POST` da API                                                          |
| editar/desativar/reativar data     | `contacts.write`  | a rota `/important-dates/{id}` não diz de quem é a data; ver `permission-matrix.md` na API |

A tela é mais restritiva que a API em um ponto: a API libera o histórico com
`contacts.read`, e a tela esconde base legal e evidência de quem não tem `lgpd.read`.
Mostrar menos é seguro; o backend continua sendo a fonte de verdade da autorização.

## Ações que exigem confirmação

Registrar saída e bloquear passam por diálogo. Não é cerimônia: as duas são a resposta a um
pedido da pessoa, e registrá-las por engano é registrar uma vontade que ela não manifestou.
A confirmação diz o que acontece — bloqueio, por exemplo, é mais forte que a saída, porque
nem resposta a um pedido dela sai depois.

Autorizar exige **base legal**, e o formulário explica por quê: uma permissão que ninguém
sabe de onde veio é a primeira coisa questionada quando a permissão é questionada.

## O que fica visível sem procurar

A ação de registrar saída aparece em todas as linhas, sem depender de expandir nada. Quem
está ao telefone com alguém que acabou de pedir para sair não deveria precisar caçar o
botão.

Datas desativadas não somem: ficam atrás de uma revelação que diz quantas são. Quem
desativou precisa conseguir conferir o que desativou, e a data que deixou de valer ainda
explica por que ninguém mandou nada no mês passado.
