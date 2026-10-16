# Observabilidade

Como investigar uma falha do CRM sem adivinhar, e o que o log nao pode conter.

Codigo relacionado: `Web/Middleware/RequestContextMiddleware.cs`,
`Web/Common/RequestLogSanitizer.cs`,
`Application/Common/Observability/{SensitiveData,IApplicationMetrics}.cs` e a configuracao
de Serilog e health em `Web/Program.cs`.

## Correlation ID

Toda requisicao tem um `X-Request-Id`.

- **Entra**: se o cliente mandar o header, ele e reaproveitado — e o que liga o log do
  Frontend ao da API.
- **E validado**: no maximo 128 caracteres, apenas letras, digitos, `-`, `_`, `.` e `:`.
  O valor vai para todas as linhas de log da requisicao; sem limite, um header de 1 MB
  multiplica o arquivo, e com separador de linha o cliente passa a **escrever linhas de
  log forjadas** que uma investigacao leria como evidencia. Valor recusado nao vira erro:
  vira id novo.
- **Sai**: no header `X-Request-Id` de toda resposta e no campo `requestId` de todo
  `ApiError`. O CORS expoe o header, entao o navegador consegue le-lo.

O usuario copia o id da tela de erro; o suporte procura por ele.

## O que vai para o log

Um evento por requisicao:

```
HTTP GET /api/v1/opportunities?page=2 responded 200 in 41.2 ms
```

com as propriedades estruturadas `RequestMethod`, `RequestPathWithQuery`, `StatusCode`,
`Elapsed`, `Endpoint`, `ActorId`, `XRequestId`, `TraceId`, `Application` e `Environment`.

Nivel derivado do resultado: `Information` ate 399, `Warning` de 400 a 499, `Error` a
partir de 500 ou com excecao. Um `403` nao e falha do sistema, mas tambem nao e rotina;
`Warning` e o nivel que permite filtrar tentativa de acesso negado sem ler tudo.

`ActorId` e o identificador do usuario, nao o e-mail: liga a acao ao audit sem espalhar
dado pessoal por arquivo que vive meses.

Os eventos `Request starting` / `Request finished` do proprio ASP.NET Core estao em
`Warning` (`MinimumLevel.Override("Microsoft.AspNetCore")`). Eles duplicam o evento acima
**e** registram a URL inteira, com a query string crua — que e onde passam `?token=` de
redefinicao de senha e `?email=` de exportacao LGPD.

## O que nunca vai para o log

`SensitiveData` classifica **por nome de campo**, nao por formato do valor: reconhecer
"isso parece um JWT" falha no primeiro segredo que nao pareca um JWT.

- **Segredo** — qualquer campo cujo nome contenha `password`, `senha`, `secret`, `token`,
  `authorization`, `apikey`, `connectionstring`, `refresh`, `captcha`, `hash`,
  `signature`, `credential`. Vira `[redacted]`.
- **Dado pessoal** — `email`, `cpf`, `cnpj`, `phone`, `telefone`, `celular`, `documento`.
  Nao da acesso a nada, mas espalha PII por log. Vira `[redacted]`.
- **Nome do parametro fica.** Saber que houve filtro por e-mail ajuda a investigar; saber
  qual e-mail nao. Redigir demais e tao ruim quanto redigir de menos: um log sem contexto
  nao responde nada, e a proxima pessoa desliga a redaction inteira.

Conteudo de anexo nunca e logado — nem o binario, nem o texto extraido.

## Health

| Endpoint | O que responde |
| --- | --- |
| `GET /health/live` | o processo esta de pe |
| `GET /health/ready` | as dependencias essenciais respondem (hoje: banco) |

```json
{
  "status": "Healthy",
  "totalDurationMs": 12.4,
  "checks": [{ "name": "db", "status": "Healthy", "durationMs": 11.8 }]
}
```

Nome, status e duracao — nada mais. Os dois endpoints sao anonimos, e a descricao padrao
de um check de banco que falhou costuma ser a mensagem da excecao, **com a connection
string dentro**.

`live` responde de pe mesmo com o banco fora; e o que o orquestrador usa para decidir se
reinicia o processo. `ready` responde se adianta mandar trafego.

## Metricas

`IApplicationMetrics` (`Count` e `Duration`) existe para que instrumentar nao dependa de
haver plataforma escolhida. A implementacao padrao — `NoOpApplicationMetrics` — descarta;
ligar Prometheus, OpenTelemetry ou um agente do provedor e trocar um registro de DI.

`RequestMetricsMiddleware` ja usa a fronteira, para que ela seja real e nao uma interface
que ninguem chama: emite `http.server.requests` (contador) e `http.server.duration`, com
as tags `method`, `endpoint` e `status`.

`endpoint` e o **template da rota**, nao o caminho: `/api/v1/opportunities/{id}` e uma
serie; o caminho com o GUID seriam milhoes, e requisicao que nao casou rota nenhuma cai
toda em `unmatched` — senao cada caminho tentado por um scanner viraria uma serie propria.
Cardinalidade alta nao aparece como erro: aparece como coletor caindo semanas depois.

A requisicao que terminou em excecao tambem e contada. A serie que mais importa e a que
falha; se a excecao pulasse a contagem, o grafico ficaria mais bonito exatamente quando a
producao esta pior.

A escolha e decisao de infraestrutura que ainda nao precisa ser tomada, e que, tomada
cedo, entra no codigo de dominio e sai de la com dificuldade.

Metrica nao substitui log nem audit: **log** conta o que aconteceu em uma requisicao,
**audit** conta quem fez o que, **metrica** conta quantas vezes e quao rapido.

## Investigando

### "Deu erro na tela"

1. Peca o id que aparece na mensagem de erro (`requestId`).
2. `XRequestId="<id>"` no agregador, ou `grep '<id>' logs/log-*.txt`.
3. A linha `responded 500` traz `Endpoint`, `ActorId` e `Elapsed`. A excecao esta na
   entrada `Erro nao tratado` com o mesmo `RequestId`.
4. Com `ActorId` e o horario, o audit (`GET /api/v1/audit-logs`) mostra o que aquele
   usuario fez em volta.

### "Fulano nao consegue fazer X"

1. Filtre por `ActorId="<id do usuario>"` e `StatusCode=403`.
2. `Endpoint` diz qual acao foi negada.
3. Cruze com `docs/security/permission-matrix.md`: a linha do endpoint diz qual capability
   ele exige, e a tabela por papel diz se o papel dele a tem.
4. `forbidden_outside_ownership` no corpo do erro significa outra coisa: a permissao
   existe, mas o registro nao e dele.

### "A API ficou lenta"

1. Filtre por `Elapsed > 1000`. `Endpoint` agrupa por operacao.
2. `GET /health/ready` diz se o banco esta respondendo.
3. `StatusCode=429` indica rate limit, nao lentidao.

### "Isso aconteceu antes?"

O log responde por requisicao e tem a retencao do arquivo (rotacao diaria). O audit
responde por **registro** e nao rotaciona: para "quem mudou o dono desta oportunidade em
marco", a pergunta e de audit, nao de log.
