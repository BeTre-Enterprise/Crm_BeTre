import { Component, Input } from '@angular/core';

/**
 * Lista de definição: pares rótulo/valor de um registro.
 *
 * "Nome / Mariana Suzano", "Criado em / 29/08/2026", "Status / Ativo". Existia escrita à mão em
 * 21 arquivos, 112 pares no total, cada tela com a sua marcação — `<article><span>rótulo</span>
 * <strong>valor</strong></article>` era a forma mais comum, mas não a única.
 *
 * NÃO é `KpiCard`. Um KPI é um número que muda e merece peso visual; "Nome" não é KPI. A
 * confusão tinha custo real: no detalhe de usuário, quatro cartões grandes repetiam exatamente o
 * que o cabeçalho logo acima já dizia.
 *
 * A marcação é `<dl>` de verdade, com `<dt>`/`<dd>` — é o elemento que existe para isto, e é o
 * que faz um leitor de tela anunciar "Nome, Mariana Suzano" como um par em vez de dois textos
 * soltos. O `<div>` entre `<dl>` e os pares é válido em HTML5 e é o que permite agrupá-los.
 */
@Component({
  selector: 'app-description-list',
  templateUrl: './description-list.html',
  styleUrl: './description-list.scss',
})
export class DescriptionList {
  /** `grid` distribui os pares em colunas; `stack` empilha, para painel lateral estreito. */
  @Input() layout: 'grid' | 'stack' = 'grid';
}
