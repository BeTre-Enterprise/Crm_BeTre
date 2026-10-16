# Painel e Minha operação

## Painel executivo

Responde **como está a operação comercial?**. A fronteira com `Minha operação` está em
[`dashboard-boundary.md`](dashboard-boundary.md), e a tela diz isso em voz alta: quem chegou
procurando a própria fila encontra o link para a página que responde isso.

### Os números vêm prontos

Todos, sem exceção, de `GET /api/v1/analytics/pipeline` e `/analytics/conversion`. A tela
**formata**; ela não divide, não pondera e não calcula média. Uma segunda conta divergiria da
primeira no primeiro caso de borda, e a divergência só apareceria no fechamento do mês, quando
ninguém mais sabe qual das duas estava certa.

As definições oficiais — numerador, denominador, período, fuso e tratamento de removidos — estão
em [`Leads_API/docs/analytics/commercial-metrics.md`](https://github.com/BeTre-Enterprise/Leads_API/blob/main/docs/analytics/commercial-metrics.md).
Cada cartão traz a definição resumida embaixo do número, porque uma taxa sem definição é lida
como quem lê quiser.

### Os quatro do topo

Escolhidos, e não "todos os que a API devolve":

| Cartão                 | Por que este                |
| ---------------------- | --------------------------- |
| **Funil aberto**       | onde a operação está        |
| **Previsão ponderada** | quanto disso é realista     |
| **Taxa de ganho**      | como a operação se comporta |
| **Ciclo de venda**     | quanto tempo ela leva       |

Um cartão por métrica disponível transformaria a primeira tela numa lista de números sem
hierarquia — que é onde nenhum deles é lido.

### Ausência tem palavra

A API distingue "sem denominador" de "zero", e a tela preserva a distinção:

| Situação                        | O cartão diz                                                                |
| ------------------------------- | --------------------------------------------------------------------------- |
| nenhum negócio fechado          | _Sem dados no período_ + "Nenhum negócio fechado no período"                |
| nenhuma venda                   | _Sem dados no período_ + "Nenhuma venda fechada no período"                 |
| nenhum aberto com probabilidade | _Sem dados no período_ + "Nenhum negócio aberto tem probabilidade estimada" |

E **sem denominador não há tom**: pintar de vermelho um mês sem fechamentos afirmaria uma queda
que ninguém mediu.

### A amostra aparece

Todo cartão de taxa traz "3 de 8 negócios fechados no período"; o ciclo traz "3 vendas na
amostra". "38%" não diz se são 3 de 8 ou 380 de 1000, e as duas leituras sustentam decisões
diferentes — a primeira não sustenta nenhuma.

### Cor não é o único indicador

Cada tom vem com um símbolo (`▲`, `▼`, `!`) e um rótulo acessível ("Acima do esperado", "Merece
atenção"). Quem não distingue as cores, usa alto contraste ou lê por leitor de tela recebe a
mesma informação.

### Gargalo com amostra

"Onde os negócios mais demoram" só aparece com **três ou mais passagens concluídas** na etapa.
Apontar a etapa mais lenta entre duas passagens transformaria acaso em diagnóstico.

O tempo por etapa vem do histórico de movimentações, não do estado atual — e a tabela diz quantas
passagens sustentam cada mediana.

### Divulgação progressiva

Receita recorrente, distribuições por origem e responsável e motivos de perda ficam atrás de
`Detalhe analítico`, fechado por padrão. Eles respondem a segunda pergunta, e a segunda pergunta
não pode competir com a primeira.

O TCV declara quantos negócios ficaram de fora por prazo indeterminado, em vez de escondê-los:
somar um horizonte arbitrário inventaria receita que ninguém contratou.

### Responsivo

A tabela de etapas rola **dentro de si**, não a página. "Responsivo" não pode ser a página
inteira andando de lado. Abaixo de 640px o cabeçalho do funil empilha, e os cartões usam
`auto-fit` — nunca menos de 15rem, que é a largura em que um número com moeda ainda cabe numa
linha.

### O que saiu

- **`app-quick-actions`** — a grade de atalhos de criar/abrir. Criar agora é o menu `Criar`,
  filtrado por capability; navegar é o menu lateral, reorganizado por frequência de uso. Um
  terceiro caminho para os dois era um catálogo para manter em sincronia com ambos.
- **`DashboardService.getOverview`** — o Painel lê analytics, e `Minha operação` lê `my-work`.
  Um método sem chamador é o que a próxima pessoa mantém sem saber por quê.

## Minha operação

`/app/my-work` responde **o que eu preciso fazer agora**, no escopo da pessoa autenticada:

- leads atribuídos e pendentes;
- oportunidades atribuídas, com valor em aberto;
- atividades atrasadas, de hoje e próximas;
- estimativas em rascunho;
- propostas em rascunho e enviadas aguardando retorno;
- a fila priorizada, com o ranking vindo do servidor.

Ela lê `GET /api/v1/crm/my-work` e `GET /api/v1/crm/work-queue`. **A ordem da fila não é
recalculada aqui**: reordenar no cliente faria a primeira página deixar de ser "o mais urgente"
e passar a ser "o mais urgente entre os vinte que couberam".

## Filtros e link

Os dois recortes ficam em query params, para a tela ser linkável:

```text
from=2026-05-01
to=2026-05-31
ownerId=<selecionado no dropdown>
```

`ownerId` só aparece para quem tem `users.read`; sem a capability, a UI nem envia o parâmetro.
Valores inválidos na URL caem no padrão em vez de virarem `NaN` ou de recusar a leitura — a
regra e o porquê estão em `core/navigation/list-url-state.ts`.

## Estados

Ambas usam os primitives compartilhados `PageHeader`, `FilterBar`, `EmptyState`, `LoadingState`
e `ErrorState`. Falha de API mostra `ErrorState` local; os interceptors globais continuam
responsáveis pelos erros transversais, como sessão expirada.

`Minha operação` usa `KpiCard`; o Painel usa `MetricCard`, que é o mesmo cartão com três coisas
a mais — a frase no lugar do número ausente, a amostra que sustenta a leitura, e o símbolo que
acompanha a cor.
