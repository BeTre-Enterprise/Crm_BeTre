# Anexos

Anexo e o unico lugar onde o usuario coloca **bytes arbitrarios** no servidor. Este
documento e a regra que faz "arbitrarios" parar em um conjunto pequeno e conhecido.

Codigo: `Application/Modules/CommercialRecords/AttachmentPolicy.cs`,
`Application/Modules/CommercialRecords/Interfaces/IAttachmentFileStorage.cs`,
`Infrastructure/Modules/CommercialRecords/AttachmentFileStorage.cs`,
`Web/Controllers/AttachmentsController.cs`.

## Os dois caminhos

| Endpoint | Para que serve |
| --- | --- |
| `POST /api/v1/attachments/upload` | conteudo entra no CRM: valida, grava, calcula checksum e registra metadata |
| `POST /api/v1/attachments/metadata` | registra anexo que vive **fora** do CRM, apontado por `externalReference` |

O segundo **nao aceita mais chave de armazenamento**. Aceitar a chave do cliente permitia
registrar metadata apontando para o arquivo de outra pessoa e baixa-lo pelo proprio
registro. Chave e endereco interno: quem a define e o servidor, no upload.

## O que e aceito

| Categoria | Extensoes |
| --- | --- |
| Documento | `.pdf`, `.doc`, `.docx`, `.txt`, `.csv` |
| Planilha e apresentacao | `.xls`, `.xlsx`, `.ppt`, `.pptx` |
| Imagem | `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp` |
| Compactado | `.zip` |

Nao ha caso de uso comercial para `.svg` (que e HTML com script), `.html`, executavel ou
documento com macro — e cada um deles e um caminho para execucao no navegador de outra
pessoa ou no servidor.

**Limite por arquivo: 10 MB.** O limite do request e maior apenas pelo overhead do
multipart; sem um limite proprio, um arquivo sozinho ocuparia o request inteiro.

## Como a verificacao acontece

Tres coisas precisam concordar — extensao, tipo declarado e assinatura do conteudo.
Confiar so no `Content-Type` e confiar no cliente; confiar so na extensao e confiar no nome
do arquivo.

1. **Extensao** precisa estar na allowlist.
2. **Tipo declarado**, quando o cliente manda um tipo conhecido que contradiz a extensao,
   recusa. `application/octet-stream` nao contradiz nada — navegador e cliente HTTP mandam
   isso o tempo todo.
3. **Assinatura** (magic number) precisa bater, nos formatos que tem uma estavel. Exigir
   assinatura de um `.txt` seria recusar arquivo valido.

A validacao acontece **antes** de gravar. Escrever primeiro e apagar depois deixa lixo no
disco a cada tentativa recusada.

## Nome de exibicao nao e chave

- **Nome de exibicao** e dado do usuario: passa por `SafeDisplayName`, que remove caminho e
  caractere invalido. `../../../etc/passwd` vira `passwd`.
- **Chave de armazenamento** e endereco, derivada no servidor:
  `{tipoDeEntidade}/{entityId:N}/{guid:N}{extensao}`. Nao carrega nada que o usuario tenha
  escrito.

O `entityType` tambem e sanitizado antes de virar pasta, e so tipos conhecidos passam pela
validacao da entidade vinculada — mas a sanitizacao existe de qualquer forma: defesa que
depende de outra defesa ter funcionado nao e defesa.

Toda resolucao de caminho confere que o resultado esta **sob a raiz**, comparando com o
separador no fim: sem ele, uma raiz `/data/attachments` aceitaria `/data/attachments-publico`,
que e outro diretorio.

## Download

Exige a capability `attachments.download` e o anexo precisa estar vinculado a uma entidade
existente — o vinculo e validado no registro. A leitura no CRM e da organizacao inteira
(ver `permission-matrix.md`), entao quem pode ler a entidade pode baixar o anexo dela.

Tres cabecalhos, tres motivos:

- `X-Content-Type-Options: nosniff` — impede o navegador de decidir por conta propria que
  um `.txt` e HTML;
- `Content-Disposition: attachment` — evita que o arquivo abra na propria origem, que e
  como um anexo vira script rodando no dominio do CRM;
- `Cache-Control: no-store` — mantem documento comercial fora do cache em disco de quem
  baixou.

O `Content-Type` servido e o **canonico da extensao**, nunca o que o cliente declarou no
upload.

A raiz de armazenamento nao e servida estaticamente: nao ha `UseStaticFiles` apontando para
ela, e o unico caminho ate os bytes e este endpoint.

## Integridade

Todo upload grava o **SHA-256** do conteudo. Permite detectar o anexo que sumiu ou foi
trocado no armazenamento sem que o registro tenha mudado.

Anexos anteriores a `CRM034` tem checksum nulo: calcular exige ler cada arquivo, e isso e
operacao, nao migration. O campo e nulo tambem em anexo registrado por referencia externa,
onde o CRM nao tem os bytes.

## Audit

`AttachmentUpload` e `AttachmentDownload` registram id, nome, tipo, tamanho e checksum —
**nunca** o conteudo, nem o texto extraido dele. `AttachmentDownload` registra origem (IP e
user agent): "quem baixou o que" e a pergunta que aparece depois de um vazamento, nunca
antes.

## Object storage no futuro

`IAttachmentFileStorage` fala em chave opaca e `Stream`, nao em caminho de arquivo. Trocar
disco local por object storage e implementar a interface de novo — sem que nenhuma camada
acima saiba a diferenca, e sem mudar o contrato da API: o cliente conhece o anexo pelo id.
