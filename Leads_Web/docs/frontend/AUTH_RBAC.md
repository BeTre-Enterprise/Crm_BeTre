# Autenticação e RBAC

Atualizado em: 2026-06-19

## Fluxo

- Login/refresh/logout/me: `/api/v1/auth/*`.
- Access token mantido somente em memória por `TokenStorageService`; refresh token permanece em cookie HttpOnly do backend.
- No reload, `restoreSession()` chama `POST /api/v1/auth/refresh`; versões antigas têm a chave `betre.crm.accessToken` removida do `localStorage` durante a inicialização.
- `authGuard` protege `/app`; `capabilityGuard` usa `route.data.capabilities`.
- Alteração de e-mail: `POST /api/v1/auth/email-change-request`, envia solicitação à equipe e registra auditoria; não altera o e-mail imediatamente.

## Papéis e capabilities

Os quatro papéis descrevem quem a pessoa é no time:

- `Admin`: administração completa.
- `GestorComercial`: gestão comercial/funil.
- `Comercial`: operação com escrita.
- `Leitura`: consulta sem escrita.

O que a interface pode oferecer, porém, não vem do papel: vem do mapa de capabilities que
o backend envia em `/auth/login` e `/auth/me` — nome da capability para escopo (`mine`,
`team`, `all`). A granularidade vive ali, e não na quantidade de papéis.

Helpers: `auth.can(capability)`, `auth.canAll(...)`, `auth.canAny(...)`,
`auth.scopeOf(...)`, e a diretiva `*appCan`. Derivar o mapa a partir do papel aqui seria
manter uma segunda cópia da matriz de permissões — e a cópia que diverge é a que engana.

`npm run capabilities:check` reprova qualquer decisão de interface tomada por papel.

## Usuários

- Somente Admin acessa gestão de usuários.
- Criar usuário depende de SMTP para comunicação inicial/confirmação.
- Desativar preserva histórico; excluir remove definitivamente quando permitido.
- UI e backend bloqueiam exclusão do próprio usuário e de qualquer usuário com papel Admin.
- Após exclusão bem-sucedida, frontend navega para `/app/users`.
- Fluxo de autoexclusão com confirmação por e-mail ainda não existe; tratar como gap, não contornar pela administração.

Toda mudança de permissão nasce na matriz do backend. Do lado do Frontend, basta consumir
a capability nova: rota, menu, template e teste passam a perguntar por ela, e os guards
`capabilities:check` e `navigation-routes.spec.ts` reprovam quem esquecer um dos lados.

Endpoints públicos de login, refresh, recuperação, reset e solicitação de acesso possuem políticas dedicadas de rate limit. A resposta 429 mantém o shape `ApiError`.

Além do limite por IP, cinco falhas em quinze minutos para o mesmo e-mail normalizado ativam lockout persistente de 15 minutos. Reincidências elevam a duração para 30 e 60 minutos. O banco armazena somente HMAC do identificador; login bem-sucedido limpa a ocorrência e a API nunca diferencia usuário inexistente de senha incorreta.
