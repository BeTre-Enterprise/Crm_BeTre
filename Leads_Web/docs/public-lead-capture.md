# Captura publica de leads

O site oficial da BeTre continua sendo a landing publica:

```text
https://www.betre.com.br
```

O `LeadsWeb` nao substitui esse site e nao deve hospedar uma nova landing page de marketing. A
rota abaixo existe apenas como helper tecnico para desenvolvimento e QA local:

```text
/public/lead-test
```

## Endpoint publico

O site publico deve enviar leads para:

```text
POST /api/v1/leads
Content-Type: application/json
```

## Payload esperado

Campos minimos:

```json
{
  "name": "Maria Silva",
  "email": "maria@empresa.com",
  "message": "Quero falar com a BeTre sobre automacoes.",
  "consentAccepted": true,
  "captchaToken": "token-do-provedor"
}
```

Campos recomendados:

```json
{
  "phone": "+55 11 99999-9999",
  "company": "Empresa Exemplo",
  "service": "Software sob medida",
  "subject": "Contato comercial",
  "source": "betre-site",
  "consentVersion": "site-2026-05",
  "page": {
    "path": "/contato",
    "referrer": "https://www.google.com/"
  },
  "client": {
    "userAgent": "Mozilla/5.0 ..."
  },
  "utmSource": "google",
  "utmMedium": "cpc",
  "utmCampaign": "campanha"
}
```

## Captcha

O `captchaToken` deve ser gerado pelo provedor usado no site oficial antes do submit. O helper
local permite preencher o token manualmente ou usar `publicLeadCapture.testCaptchaToken` no
environment de desenvolvimento.

Configuracao frontend (via `.env` da raiz, injetada no build):

```env
OFFICIAL_SITE_URL=https://www.betre.com.br
CAPTCHA_SITE_KEY=           # site key Turnstile (pública)
CAPTCHA_TEST_TOKEN=         # só helper local; em HML/prod deixe vazio
CONSENT_VERSION=betre-site-hml
API_PUBLIC_URL=https://api-crm-hml.betre.com.br
```

`npm start` / `npm run build` / Docker rodam `tools/inject-web-env.mjs` e geram os `environment*.ts`.

## Page e client

O site oficial deve preencher:

- `page.path`: caminho da pagina onde o formulario foi enviado.
- `page.referrer`: `document.referrer`, quando houver.
- `client.userAgent`: `navigator.userAgent`, quando fizer sentido enviar.

O backend pode sobrescrever metadados tecnicos sensiveis com dados da requisicao real.

## Tratamento de erros

- `400`: payload invalido, captcha invalido ou erros de validacao por campo.
- `415`: o site nao enviou JSON com `Content-Type: application/json`.
- `429`: limite de requisicoes excedido.
- `500`: erro interno da API.

O site publico deve mostrar mensagens claras, sem expor detalhes tecnicos ao visitante.

## Teste local

1. Suba o backend `LeadsApi`.
2. Suba o frontend `LeadsWeb`.
3. Acesse `http://localhost:4200/public/lead-test`.
4. Preencha os campos e envie.

Essa rota nao usa o shell autenticado e nao deve aparecer como item de menu do CRM.
