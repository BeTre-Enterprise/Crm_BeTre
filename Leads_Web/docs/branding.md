# Identidade do produto no frontend

Onde moram nome, logo, endereços institucionais e contato — e por que num lugar só.

**Isto não é white-label.** Não há seletor de organização, editor de marca nem tema por
cliente, e não é para haver nesta fase. Os valores são os da BeTre e são fixos no código. O
que existe aqui é um dono.

## O dono

`src/app/shared/branding/`:

| Arquivo           | O que guarda                                                             |
| ----------------- | ------------------------------------------------------------------------ |
| `brand-assets.ts` | caminhos dos arquivos de imagem                                          |
| `app-branding.ts` | `APP_BRANDING` — os fatos de identidade — e os dois auxiliares de título |

```ts
APP_BRANDING.productName; // 'Crm_BeTre'    — como o produto se chama para quem usa
APP_BRANDING.companyName; // 'BeTre'        — a empresa dona do produto
APP_BRANDING.siteUrl; // site institucional
APP_BRANDING.appUrl; // onde o CRM responde em produção
APP_BRANDING.commercialEmail; // contato oferecido a quem não tem acesso
APP_BRANDING.assets; // os mesmos de brand-assets.ts
```

## Título de aba: dois, e a diferença importa

```ts
pageTitle('Leads'); // 'Leads - Crm_BeTre'
publicPageTitle('Proposta comercial'); // 'Proposta comercial - BeTre'
```

Tela interna assina com o **produto**; tela pública assina com a **empresa**. Quem abre uma
proposta compartilhada é o cliente, e o nome do CRM que a BeTre usa por dentro não diz nada a
ele.

A distinção já existia e estava certa — como uma string ligeiramente diferente no meio de 73
iguais, sem nada explicando por quê. Nesse estado ela estava a um "padroniza isso" de
distância de ser desfeita. Agora tem nome e teste.

## O que o guarda cobre

`npm run branding:check` recusa, fora de `shared/branding`:

- endereço institucional (`www.betre.com.br`, `crm.betre.com.br`);
- contato comercial (`comercial@betre.com.br`);
- sufixo de título escrito à mão (`- Crm_BeTre'`).

**O que ele não cobre, de propósito:** menção ao nome dentro de prosa. Texto de tutorial,
mensagem de e-mail e rótulo que dizem "Crm_BeTre" continuam livres — citar o nome é conteúdo,
não configuração, e um guarda que persegue toda menção obriga a interpolar variável no meio de
frase para nada.

## Onde isto encosta em SaaS futuro

Em nada, hoje — e é o ponto. A ADR-0010 do `Leads_API` guarda os seams que mantêm a porta
aberta, e `seams-de-plataforma.md` mapeia o lado do backend. Deste lado, a preparação inteira
cabe em uma frase: **a identidade tem um dono, então dar uma origem a ela depois é mexer em um
arquivo**.

Se algum dia parte disto vier da API, é `APP_BRANDING` que ganha uma origem — e nenhuma tela
precisa saber. Até lá não há bootstrap, não há cache e não há chamada: constante lida na
compilação, custo zero, nenhuma complexidade na tela.
