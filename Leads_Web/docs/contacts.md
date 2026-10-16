# Contacts

A FE-010 adiciona o módulo operacional de contatos em `/app/contacts`.

## Rotas

```text
/app/contacts
/app/contacts/new
/app/contacts/:id
/app/contacts/:id/edit
```

## Fluxo

- A lista permite buscar por nome, e-mail, telefone ou cargo.
- O filtro de company usa `CompanySelect`, sem exigir GUID manual do usuário.
- O filtro de owner aparece apenas para `Admin`.
- O detalhe destaca company vinculada, owner, contato principal e ações rápidas de e-mail, telefone e WhatsApp.
- Criar e editar contato exige company e nome.
- Exclusão fica visível apenas para `Admin` e sempre usa confirmação.
- Duplicidades podem ser consultadas no detalhe; merge fica restrito a perfis com escrita.

## Componentes reutilizáveis

```text
src/app/features/contacts/components/contact-select
src/app/features/contacts/components/contact-summary
src/app/features/contacts/components/contact-duplicates
```

`ContactSelect` deve ser usado por opportunities, activities e outros formulários que precisem vincular contato.
`ContactSummary` deve ser usado em cards de contexto comercial, detalhe e abas relacionadas.

## RBAC

- `Admin`: consulta, cria, edita, exclui e faz merge.
- `Comercial`: consulta, cria, edita e faz merge.
- `Leitura`: consulta sem ações de escrita.

A autorização final continua sempre no backend; a UI apenas remove ações indevidas para reduzir erro operacional.
