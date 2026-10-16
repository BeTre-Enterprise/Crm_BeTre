# Fronteira do cliente de API

Regra única de como o frontend fala com a `Leads_API`, e como falha de forma previsível.
Complementa [`api-client.md`](api-client.md) (onde ficam as chamadas) e
[`error-handling.md`](error-handling.md) (comportamento por status).

A decisão de contrato correspondente é a
**ADR-0006** do `Leads_API` (`docs/architecture/adr-0006-contratos-de-api.md`), e o padrão
operacional está em `docs/api-standards.md` do mesmo repositório.

---

## 1. O cliente HTTP é a fronteira

```
Controllers da Leads_API
        │  HTTP (URL, parâmetros, status, objeto)
        ▼
Leads_Web/src/app/core/api/generated
        │
        ▼
serviços de feature e telas
```

- A chamada declara a URL, os parâmetros e o tipo da resposta.
- Endpoint novo ou alterado entra no serviço e no modelo de `core/api/generated`, no mesmo ciclo da mudança da API.

## 2. Quem pode falar HTTP diretamente

**Regra:** uma feature consome a API pelo cliente em `core/api/generated`.

A regra é imposta por lint (`no-restricted-imports` sobre `HttpClient` em
`src/app/features/**` e `src/app/shared/**`), com uma lista explícita de exceções em
`eslint.config.js`.

### Por que a lista de exceções existe

Não é dívida por descuido. Parte das operações do cliente devolve
`Observable<StrictHttpResponse<void>>` porque a resposta não foi tipada. Enquanto o método
não declarar o objeto, HTTP manual com modelo escrito à mão é a opção honesta.

### Como sair da lista

Na Issue que evolui o módulo:

1. tipar a resposta no serviço e no modelo de `core/api/generated`;
2. trocar as chamadas manuais do serviço por esse método;
3. **remover a entrada** de `SERVICES_WITH_LEGACY_MANUAL_HTTP` em `eslint.config.js`.

Um serviço novo que não esteja na lista falha o lint — a escolha entre usar o cliente
gerado e declarar por que não dá acontece no PR, não depois.

## 3. Adapters de domínio da UI

O cliente HTTP devolve o contrato; a tela consome o que precisa. Um serviço de feature
pode existir para:

- compor mais de uma chamada em um resultado que a tela usa como unidade;
- traduzir filtros da UI para os parâmetros do contrato;
- fixar defaults de listagem (página, ordenação).

O que ele **não** faz: recriar um DTO paralelo ao do contrato só para mudar nomes de campo.
Modelo escrito à mão existe apenas onde o contrato ainda não descreve a resposta (seção 2).

## 4. Erros: cada falha gera exatamente um feedback

`errorInterceptor` é o ponto único de tradução. Por status:

| Status | Destino |
| --- | --- |
| `401` | Tenta renovar a sessão uma vez; falhando, encerra e vai para `/login?reason=expired` |
| `403` | Toast de acesso negado + `/forbidden` |
| `404` | Toast informativo |
| `409` `concurrency_conflict` | **Escolha explícita de reconciliação** (seção 5) |
| `409` demais casos | Toast de conflito de estado (`lead já convertido`, `proposta não está em draft`) |
| `400`/`422` **com erros de campo** | Sem toast: o formulário mostra o erro no campo |
| `422` sem erros de campo | Toast "Operação não permitida agora" |
| `415`, `429`, `500`, `0` | Toast específico do status |

### Sem toast duplicado

O interceptor emite a mensagem genérica por `ToastService.httpError`. Se a feature tiver
algo mais específico a dizer sobre a **mesma** falha, o toast dela **substitui** o genérico
em vez de empilhar — o `catchError` da feature roda no mesmo turno síncrono de propagação
do erro, e a janela de substituição dura exatamente esse turno.

Consequência prática: uma feature pode continuar chamando `toasts.error(...)` no seu
`catchError` sem produzir mensagem duplicada, e sem precisar marcar contexto.

Para silenciar completamente uma requisição (ex.: verificação opcional em segundo plano),
use `SUPPRESS_ERROR_TOAST` no `HttpContext`.

### `code` é o que se lê, não `message`

`code` é estável (`concurrency_conflict`, `validation_error`, …) e serve para ramificar
comportamento. `message` é texto de UI e pode mudar sem aviso.

## 5. Conflito de edição concorrente

A API rejeita a escrita com **409 `concurrency_conflict`** quando o `rowVersion` enviado
não é mais o atual — alguém salvou o mesmo registro nesse intervalo.

Um toast não resolve: ele some sozinho e o usuário continua editando sobre um estado
obsoleto, de modo que a próxima tentativa sobrescreveria o trabalho do outro. Por isso o
interceptor publica o conflito em `ConcurrencyConflictService`, e
`ConcurrencyConflictPrompt` — montado no shell, ao lado do viewport de toasts — apresenta
a escolha:

- **Recarregar** — descarta o que não foi salvo e traz a versão atual;
- **Continuar editando** — mantém o texto local, com o usuário ciente da divergência.

Nunca há sobrescrita silenciosa.

### Recarregar apenas o registro

Telas de detalhe registram o próprio recarregador no construtor:

```ts
this.concurrencyConflicts.registerReloader(() => this.reload(), this.destroyRef);
```

O registro é limpo automaticamente na destruição do componente, então uma tela nunca herda
o recarregador da anterior. Sem recarregador registrado, o fallback recarrega a página
inteira — mais bruto, porém explícito.

## 6. Loading global vs. local

- **Global** (`globalLoadingInterceptor` + `GlobalLoadingService`): barra do shell, com
  atraso de 180 ms para não piscar em requisição rápida. É o padrão.
- **Local**: quando a espera pertence a uma região da tela (uma aba, um painel lateral, um
  autocomplete), marque `SKIP_GLOBAL_LOADING` no `HttpContext` e controle o estado no
  componente. Barra global para carregamento de uma aba é ruído.

Busca incremental usa `debounceTime` + `switchMap`, para que a resposta de uma digitação
anterior não sobrescreva a atual. Toda assinatura em componente usa `takeUntilDestroyed`.

## 7. Checklist de PR que toca API

- [ ] Serviço e modelo em `core/api/generated` acompanhando a URL, os parâmetros e o objeto da API.
- [ ] Serviço novo usa esse cliente, ou entrou na lista do `eslint.config.js` com justificativa.
- [ ] Erro novo tem `code` estável tratado, não `message` comparada por texto.
- [ ] Tela de edição com `rowVersion` registra recarregador de conflito.
- [ ] `npm run lint`, `npm test` e `npm run build` verdes.
