# Cliente HTTP

Atualizado em: 2026-10-14

## Locais

- Chamadas: `src/app/core/api/generated`
- URL base: `src/environments/environment.ts`

## Fluxo

Um endpoint novo ou alterado entra no serviço e no modelo de `src/app/core/api/generated`. O método declara a URL, os parâmetros e o tipo da resposta. O wrapper da feature consome esse método.

## Estado atual

- `AdminUsersService` usa o cliente para busca, detalhe, criação, edição, ativação, desativação, reset e exclusão.
- Solicitação de alteração de e-mail usa `requestEmailChange` e envia `requestedEmail`.
- `UserDto` declara como obrigatórios os campos sempre retornados; apenas `updatedAt` permanece opcional.
