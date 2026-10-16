# Labor Roles e Rate Card

## Rotas

- `/app/labor-roles`: consulta de papeis de mao de obra.
- `/app/labor-roles/new`: criacao de papel para `Admin` e `Comercial`.
- `/app/labor-roles/:id`: detalhe do papel.
- `/app/labor-roles/:id/edit`: edicao para `Admin` e `Comercial`.
- `/app/rate-card`: consulta de rates e painel de rate vigente.
- `/app/rate-card/new`: criacao de rate para `Admin` e `Comercial`.
- `/app/rate-card/:id`: detalhe do rate.
- `/app/rate-card/:id/edit`: edicao para `Admin` e `Comercial`.

## Fluxo operacional

Labor roles definem os papeis tecnicos usados em estimates. Rate card define o valor hora por
papel, moeda e periodo de vigencia. A tela de rate vigente consulta `GET /api/v1/rate-card/current`
para validar qual valor sera usado em uma data especifica.

## Filtros

Labor roles aceitam busca textual e situacao ativo/inativo. Rate card aceita filtro por papel,
moeda e data de referencia. Os filtros sao refletidos em query params para manter navegacao
linkavel.

## Permissoes

`Admin`, `Comercial` e `Leitura` consultam. Apenas `Admin` e `Comercial` criam, editam, desativam
papeis ou excluem rates.

## Conflitos

Quando a API retorna conflito de vigencia, duplicidade ou periodo invalido, a UI mostra mensagem
orientada para corrigir papel, moeda e datas antes de salvar.

## Reuso

`LaborRoleSelect` fica disponivel para estimates e outros formularios comerciais que precisem
selecionar papel tecnico sem expor GUID ao usuario.
