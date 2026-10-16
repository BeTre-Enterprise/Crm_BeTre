# Timeline, notas e anexos por entidade

A FE-015 adiciona painéis reutilizáveis para contexto operacional de entidades comerciais.

## Entidades suportadas

Os painéis usam `EntityContext`:

```ts
{
  entityType: 'Lead' | 'Company' | 'Contact' | 'Opportunity' | 'Estimate' | 'Proposal',
  entityId: string,
  label?: string
}
```

O mesmo contexto alimenta:

- `app-entity-timeline-panel`
- `app-entity-notes-panel`
- `app-entity-attachments-panel`

## Integração

Os componentes consomem o cliente HTTP:

```text
GET  /api/v1/timeline
GET  /api/v1/notes
POST /api/v1/notes
GET  /api/v1/attachments
POST /api/v1/attachments/metadata
POST /api/v1/attachments/upload
GET  /api/v1/attachments/{id}/content
```

## Uso nas telas

Os painéis já estão plugados nos detalhes de:

- Lead
- Company
- Contact
- Opportunity
- Estimate
- Proposal

## Permissões

- `Admin`, `Comercial` e `Leitura` podem consultar timeline, notas e anexos.
- `Leitura` não vê composer de notas nem formulário de anexos.
- `Admin` e `Comercial` podem criar notas, registrar referências externas e enviar anexos reais.

## UX

Timeline usa badges por origem do evento, data clara e resumo do histórico. Notas têm composer enxuto e lista interna. Anexos aceitam upload real, referência externa e download do arquivo armazenado.
