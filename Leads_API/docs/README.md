# Documentação — Leads_API

Índice do que permanece ativo. Docs one-shot, camadas antigas e planos sem runtime foram removidos.

## Obrigatórios (testes leem)

| Doc | Uso |
| --- | --- |
| [data/schema-inventory.md](data/schema-inventory.md) | Paridade EF ↔ inventário |
| [data/lifecycle-matrix.md](data/lifecycle-matrix.md) | Matriz de fim de vida |
| [security/permission-matrix.md](security/permission-matrix.md) | Capabilities × roles × endpoints |

## Arquitetura

- [architecture/README.md](architecture/README.md) — índice ADR-0001…0011
- [architecture/seams-de-plataforma.md](architecture/seams-de-plataforma.md)

## Dados e migrations

- [data/compatibility-map.md](data/compatibility-map.md)
- [data/migration-playbook.md](data/migration-playbook.md)
- [data/evolution-guardrails.md](data/evolution-guardrails.md)
- [data/reference-catalogs.md](data/reference-catalogs.md)
- [data/referential-integrity.md](data/referential-integrity.md)
- [data/duplicate-identity.md](data/duplicate-identity.md)
- [data/lead-triage.md](data/lead-triage.md)

## Segurança e operação

- [security/audit.md](security/audit.md)
- [security/attachments.md](security/attachments.md)
- [security/session-and-headers.md](security/session-and-headers.md)
- [security/user-provisioning.md](security/user-provisioning.md)
- [deploy/release-runbook.md](deploy/release-runbook.md)
- [quality/read-model-performance.md](quality/read-model-performance.md)
- [observability.md](observability.md)

## Contratos HTTP

- [api-standards.md](api-standards.md)
- [filtering-and-sorting-guide.md](filtering-and-sorting-guide.md)

## Domínio comercial

- [commercial/](commercial/) — pricing, propostas, acordos, notificações, work-queue
- [analytics/commercial-metrics.md](analytics/commercial-metrics.md)
- [timeline/event-catalog.md](timeline/event-catalog.md)

## Módulos (guia de feature)

| Doc | Tema |
| --- | --- |
| [activities.md](activities.md) | Agenda |
| [pipeline-opportunities.md](pipeline-opportunities.md) | Funil |
| [lead-qualification.md](lead-qualification.md) | Qualificação |
| [rate-card.md](rate-card.md) | Tabela de preço |
| [service-catalog.md](service-catalog.md) | Catálogo |
| [global-search.md](global-search.md) | Busca |
| [important-dates.md](important-dates.md) | Datas |
| [communication-preferences.md](communication-preferences.md) | Preferências |
| [communication-templates.md](communication-templates.md) | Templates |
| [communication-automations.md](communication-automations.md) | Automações |
