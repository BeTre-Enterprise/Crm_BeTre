# Sessão, cookies e cabeçalhos

Threat model curto das decisões de sessão do CRM, e por que cada uma é o que é.

Código: `Web/Controllers/AuthController.cs` (cookie), `Application/Auth/AuthService.cs`
(rotação e detecção de reuso), `Web/Program.cs` (CORS, headers, rate limit).

## O que já existia

Este documento registra **hardening**, não reescrita. O baseline anterior já tinha:
`PasswordHasher` do ASP.NET Core, access token em memória no Frontend (nunca em
`localStorage`), refresh em cookie `HttpOnly` com rotação, lockout progressivo por
identificador, rate limit por IP nos endpoints de autenticação, allowlist de CORS,
HTTPS/HSTS e os cabeçalhos básicos. Nada aqui piora esse baseline.

## Onde cada token vive

| Token | Onde | Por quê |
| --- | --- | --- |
| Access token (JWT, curto) | memória do Frontend | `localStorage` é legível por qualquer script que entre na página; memória morre com a aba |
| Refresh token (longo) | cookie `HttpOnly` | o Frontend nunca o lê, então um XSS não consegue copiá-lo |

O access token curto é o que limita o estrago de um vazamento; o refresh longo é o que
evita pedir senha a cada hora. Os dois juntos só funcionam porque estão em lugares
diferentes: refresh em `localStorage` teria o pior dos dois.

## Atributos do cookie de refresh

| Atributo | Valor | Decisão |
| --- | --- | --- |
| `HttpOnly` | sim | script nenhum lê o refresh |
| `Secure` | fora de desenvolvimento | em `localhost` sem TLS o cookie precisa viajar; em qualquer outro ambiente, não |
| `SameSite` | `Lax` | ver abaixo |
| `Path` | `/api/v1/auth` | o cookie não acompanha nenhuma outra chamada da API |
| `IsEssential` | sim | sem ele não há login; não é cookie de consentimento |

**`SameSite=Lax` é uma decisão, não um padrão herdado.** Frontend e API são subdomínios do
mesmo site, então `Lax` cobre o refresh — que parte do próprio app — e, ao mesmo tempo,
**nega o cookie em requisição vinda de outro site**. Essa é a defesa contra CSRF nos três
endpoints baseados em cookie; trocar por `None` exigiria abrir mão dela e introduzir token
anti-CSRF para recuperar o mesmo nível.

O `Path` restrito reduz o alcance de qualquer CSRF que passasse: mesmo que uma requisição
cross-site levasse o cookie, ela só alcançaria `login`, `refresh` e `logout` — nenhum deles
muda dado de negócio.

Escrever e apagar usam **exatamente** os mesmos atributos, de um único lugar
(`RefreshCookieOptions`). Um `Delete` com `Path` ou `SameSite` diferente do `Append` não
apaga nada: cria outro cookie, vazio, e o original continua sendo enviado. É assim que
logout deixa de deslogar, e o teste `Logout_apaga_o_cookie_com_os_mesmos_atributos` existe
para isso.

## Rotação e detecção de reuso

Todo `refresh` rotaciona: o token apresentado é revogado e um novo é emitido, com o hash do
substituto gravado no revogado.

**Rotação sozinha não protege contra roubo.** Quem copiou o cookie usa o token uma vez e
segue com a sessão — a vítima é que descobre, mais tarde, que foi desconectada. O que
denuncia o roubo é o token velho **reaparecer**: alguém está com uma cópia atrasada da
cadeia.

Nesse ponto não dá para saber quem é quem: tanto faz se quem apresentou o token velho é a
vítima (cujo cookie foi copiado e já rotacionado pelo atacante) ou o atacante (que
guardou uma cópia). Então a família inteira cai — todos os refresh tokens ativos daquele
usuário são revogados, e o evento vai para o audit como `RefreshTokenReuseDetected`, com
origem.

Custo: quem é legítimo faz login de novo. Alternativa: manter a sessão de quem roubou.

## CORS

Origens vêm de `CORS_ALLOWED_ORIGINS` — allowlist explícita, com `AllowCredentials`, porque
o refresh depende do cookie. Sem a variável, apenas desenvolvimento tem origens
(`localhost:4200` e as portas locais da API); em qualquer outro ambiente, **nenhuma origem
é aceita**. Falhar fechado é o comportamento certo para uma configuração ausente.

`X-Request-Id` é exposto (`WithExposedHeaders`): sem isso o navegador não lê o header, e o
usuário não consegue informar ao suporte o id que aparece no log da API.

## Cabeçalhos

| Cabeçalho | Valor | Por quê |
| --- | --- | --- |
| `X-Content-Type-Options` | `nosniff` | o navegador não decide sozinho que a resposta é HTML |
| `X-Frame-Options` | `DENY` | a API não é para ser enquadrada |
| `Referrer-Policy` | `no-referrer` | id de registro não vaza pela URL de origem |
| `Permissions-Policy` | tudo negado | a API não usa câmera, microfone, geolocalização, pagamento nem USB |
| `Content-Security-Policy` | `default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'; sandbox` | ver abaixo |
| `Cross-Origin-Resource-Policy` | `same-site` | outro site não embute resposta da API |
| `Strict-Transport-Security` | via `UseHsts` | fora de desenvolvimento |

**A CSP nega tudo porque esta API nunca responde página** — só JSON e bytes de anexo. Se
algum dia alguém conseguir servir HTML por aqui, o resultado é uma página que não carrega
nada, em vez de um script rodando na origem da API. O Angular tem a própria CSP, servida
pelo Frontend; esta não o alcança.

A exceção é o Swagger, que **é** uma página, com script e estilo próprios — e só é
publicado em Development (em Production não há rota `/swagger`).

O download de anexo acrescenta `Content-Disposition: attachment` e `Cache-Control:
no-store` — ver `attachments.md`.

## Mensagens que não contam demais

- **Login**: credencial inválida e conta inexistente respondem o mesmo `401` com o mesmo
  `code` e a mesma mensagem. Duas mensagens diferentes transformam o login num verificador
  de e-mail.
- **Recuperação de senha**: sempre `202`, exista a conta ou não.
- **Lockout**: responde `429` genérico, sem dizer quantas tentativas faltam.
- **Ownership**: `403` fala de ação, `404` fala de visibilidade — ver
  `permission-matrix.md`.

## Secrets

Nada sensível é versionado: connection string, `JWT_SECRET`, `CAPTCHA_SECRET`,
senha do seed e credenciais de SMTP entram por variável de ambiente, e os arquivos
`appsettings*.json` versionados trazem esses campos **vazios**.

`SecretsInRepositoryTests` reprova quando um deles chega preenchido, quando uma connection
string versionada carrega `Password=`, e quando um `.env`, `.pem` ou `.pfx` entra no
repositório. A verificação existe porque segredo commitado não volta atrás: mesmo apagado
no commit seguinte, ele fica no histórico, nos forks e nos clones.

Log e audit também não os carregam — a classificação está em `SensitiveData`, e a regra em
`docs/observability.md`.

Rotação de secret é operação, não código: trocar a variável e reiniciar. Trocar o
`JWT_SECRET` invalida todos os access tokens em circulação (efeito desejado), e os refresh
tokens continuam válidos porque são hash em banco, não JWT — o próximo `refresh` emite um
access token novo com o segredo novo.
