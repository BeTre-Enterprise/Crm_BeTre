# Cliente HTTP

> Quem pode falar HTTP diretamente, o tratamento de erro e a reconciliação de conflito de edição estão em [`api-boundary.md`](api-boundary.md).

As telas chamam serviços em `src/app/core/api/generated`. Cada método monta a URL, envia os parâmetros e tipa a resposta que o backend devolve.

## Onde fica

```text
src/app/core/api/generated
```

Código manual de integração fica fora dessa pasta:

```text
src/app/core/api/config
src/app/core/api/interceptors
src/app/core/api/services
```

## Auth e roles

O cliente cobre a sessão usada pelo código de autenticação:

- `login`
- `refreshSession`
- `logout`
- `getCurrentUser`

As roles do frontend ficam alinhadas com `src/app/core/auth/auth.models.ts`:

- `Admin`
- `GestorComercial`
- `Comercial`
- `Leitura`

## URL base

A URL raiz vem dos environments Angular:

```text
src/environments/environment.ts
src/environments/environment.development.ts
```

A chave é `apiBaseUrl`.
