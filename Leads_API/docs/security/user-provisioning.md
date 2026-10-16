# Provisionamento e ciclo de vida de acesso

Como uma pessoa ganha, mantém e perde acesso ao CRM.

Código: `Application/Modules/Users/UserManagementService.cs`,
`Infrastructure/Auth/PasswordResetTokenService.cs`, `Web/Controllers/UsersController.cs`.

## Ninguém transmite senha

O administrador **não escolhe** a senha de ninguém, e nenhuma senha viaja por e-mail.

Enquanto isso existia, a credencial ficava na caixa de entrada de duas pessoas, no log do
servidor de e-mail e em qualquer backup de qualquer uma das duas — para sempre, porque
quase ninguém troca a senha que recebeu. "Altere no primeiro acesso" é um pedido, não um
controle.

O fluxo agora:

1. `POST /api/v1/users` cria a conta com uma senha aleatória de 48 bytes que **ninguém vê**
   — ela existe só para a conta nunca ter hash previsível enquanto o convite não é aceito.
2. O convidado recebe um link para definir a própria senha.
3. Ele define a senha por `POST /api/v1/auth/reset-password`, o mesmo endpoint público da
   recuperação — não há um segundo caminho para manter em pé.

`POST /api/v1/users/{id}/reset-password` faz o mesmo para quem já tem conta, e a resposta
(`202`) diz apenas que o convite foi emitido, quando expira e quantas sessões caíram. **O
link não volta na resposta**: devolvê-lo ao administrador reconstruiria o problema que a
mudança resolveu — uma credencial circulando por um canal que não é o do dono.

## O token de convite

É o mesmo da recuperação pública: JWT assinado, validade de 30 minutos, preso a uma
**impressão digital da senha atual**.

Essa impressão digital é o que o torna de uso único **sem tabela de controle**: no instante
em que a senha muda, a impressão muda e o token para de validar. Um link vazado depois do
uso não serve para uma segunda troca.

Trinta minutos é curto de propósito: link de acesso parado em caixa de entrada é credencial
esperando ser lida por outra pessoa. Reemitir custa um clique do administrador.

## Redefinir acesso encerra tudo

`reset-password` administrativo faz três coisas, e as três importam:

1. **Descarta a senha atual.** Redefine-se acesso justamente quando a credencial vazou;
   deixá-la valendo até alguém clicar no link manteria a porta aberta.
2. **Revoga as sessões abertas.** Um refresh token válido sobreviveria à troca de senha,
   porque não é derivado dela.
3. **Emite o convite.**

A contagem de sessões encerradas volta na resposta — é o que diz ao administrador que havia
alguém usando aquela conta.

## Exclusão: quase sempre desativação

Hard delete é bloqueado quando o usuário tem histórico no CRM: leads, empresas, contatos,
oportunidades ou atividades sob sua responsabilidade, notas ou anexos criados por ele, ou
qualquer entrada de auditoria.

Apagar quem assinou uma proposta ou criou uma nota **não apaga o passado — deixa o passado
sem autor**. A mensagem de erro lista o que prende o registro e quanto de cada coisa, para
que a decisão seja redistribuir a carteira ou desativar o acesso, e não "tentar de novo".

A exceção deliberada: **usuário criado por engano e comprovadamente sem relações** pode ser
removido. Convite disparado para o e-mail errado precisa de uma saída que não seja conviver
com ele para sempre.

Continuam valendo, de antes: não é possível excluir a própria conta pela administração, nem
excluir usuário com papel `Admin`, nem desativar ou tirar o papel do **último** admin ativo.

## Desativar não redistribui

Desativar encerra o acesso; **não** mexe nos registros. As oportunidades continuam
atribuídas a quem saiu, de propósito: reatribuição automática escolheria um responsável que
ninguém decidiu, e o funil passaria a mentir sobre quem está cuidando do quê.

A redistribuição é uma ação comercial explícita — mudar o responsável, com o audit
registrando quem mudou o quê.

## Capabilities efetivas

`GET /api/v1/users/{id}/access` devolve o usuário e as capabilities que os papéis dele
concedem, com o escopo (`mine` / `team` / `all`) de cada uma.

A lista sai da matriz no servidor. Calculá-la na tela significaria reimplementar a matriz no
Frontend — que é como as duas começam a divergir, e a que diverge é a que engana: uma
interface que promete uma ação que o backend nega, ou esconde uma que ele permite.

A ausência é tão informativa quanto a presença: o papel `Leitura` simplesmente não tem
`opportunities.write` na resposta.

## Histórico

Criação, alteração de perfil, mudança de papéis, ativação, desativação, exclusão e reemissão
de acesso ficam no `AuditLog` com ator, antes e depois — e, por serem ações de acesso,
também com origem (ver `audit.md`).

A administração lê esse histórico pela consulta de audit filtrada por `entityType=User`. Uma
tela que o apresente de forma legível é assunto do Frontend, não de um segundo registro.
