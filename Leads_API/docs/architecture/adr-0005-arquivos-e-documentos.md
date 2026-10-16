# ADR-0005 — Anexos, PDFs e documentos comerciais

- **Status:** Aceita
- **Epic:** E01 (define), E03 / E10 (consomem)
- **Issue:** Leads_API#16

## Contexto

O CRM guarda anexos de registros comerciais (`AttachmentMetadata` + arquivo em disco via
`AttachmentFileStorage`) e gera PDFs de proposta. A Epic E10 torna a proposta versionada e
imutável, e a E03 endurece autorização, tipos e tamanho. Documentos históricos de clientes
reais já existem em produção e **não podem desaparecer** em nenhuma migração.

## Decisão

### 1. Metadado no banco, binário no storage

O banco guarda **apenas metadado**: id, entidade-alvo, nome original, content type,
tamanho, `StorageKey`, autor e data. O conteúdo do arquivo nunca vai para uma coluna.

O `StorageKey` é opaco e gerado pelo sistema (`{entityType}/{entityId}/{guid}-{nome}`).
Ele **não** é derivado de entrada do usuário sem sanitização e **não** é aceito do
cliente: o cliente envia o arquivo, o servidor decide onde ele mora.

### 2. Storage é uma porta, não um caminho de disco espalhado pelo código

Todo acesso a arquivo passa por `IAttachmentFileStorage` (`Application`), implementado hoje
por um storage de sistema de arquivos. Nenhum serviço de `Application` monta caminho,
chama `File.*` ou conhece `Attachments:RootPath`.

Isso é o seam que permite trocar disco por S3/Blob no futuro sem tocar em regra de negócio
(ver [ADR-0010](adr-0010-seams-para-saas-futuro.md)).

### 3. Escrita de arquivo fica fora da transação de banco

Ordem obrigatória em um upload:

1. validar autorização, tipo, tamanho e entidade-alvo;
2. gravar o binário no storage;
3. gravar o metadado no banco e confirmar a transação.

Se (3) falhar, sobra um binário órfão — situação **preferível** a um metadado apontando
para arquivo inexistente. Órfãos são reconciliáveis por varredura; metadado quebrado é
perda de histórico visível ao usuário.

A ordem inversa é proibida.

### 4. Download é sempre mediado e autorizado

Não existe URL de arquivo servida diretamente pelo servidor web nem diretório de anexos
publicado estaticamente. Todo download passa por endpoint que:

- autentica e autoriza contra a **entidade-alvo** do anexo (não contra o anexo isolado);
- resolve o `StorageKey` a partir do metadado, nunca a partir de parâmetro do cliente;
- valida que o caminho resolvido permanece sob a raiz de storage;
- devolve `Content-Disposition` com nome saneado e o content type registrado.

Autorização por obscuridade de id é explicitamente insuficiente — ver E03/`Leads_API#22`
(IDOR) e `Leads_API#24` (hardening de anexos).

### 5. Documentos gerados (PDF de proposta) são snapshots imutáveis

Um PDF de proposta é o retrato de uma **versão** da proposta no momento da geração.
Consequências normativas:

- o PDF é associado à `ProposalVersion`, não à `Proposal`;
- regerar não sobrescreve: gera um novo artefato ou é uma operação idempotente que devolve
  o artefato existente daquela versão;
- alterar a proposta cria uma nova versão; o PDF anterior permanece acessível;
- nenhuma migração de dados pode invalidar o vínculo `versão → arquivo`.

### 6. Migração de documentos preserva o arquivo, não só a linha

Qualquer Issue que remodele propostas/anexos precisa migrar **a referência ao binário**
junto com o registro, e reconciliar por contagem e por existência do arquivo no storage
(ver [ADR-0008](adr-0008-evolucao-de-dados-e-preservacao-de-producao.md)). "A tabela nova
tem o mesmo número de linhas" não é reconciliação suficiente para documentos.

### 7. Limites e tipos

Tipo e tamanho são validados no servidor, por allowlist de content type, e o limite é
configuração — não constante espalhada. Validação no frontend é conveniência de UX, nunca
o controle.

Checksum do conteúdo é registrado quando a Issue correspondente o definir; quando existir,
passa a fazer parte dos critérios de reconciliação.

## Consequências

- **Positivas:** o histórico documental sobrevive às remodelagens de E10; trocar o backend
  de storage vira uma Issue de infraestrutura isolada.
- **Custo aceito:** binários órfãos precisam de uma rotina de reconciliação eventual.
- **Risco controlado:** nenhum caminho de arquivo é derivado de entrada do usuário.

## Não é escopo

- Antivírus / sandbox de arquivo.
- Versionamento de anexos comuns (só documentos gerados são versionados).
- CDN ou URLs assinadas de terceiros.
