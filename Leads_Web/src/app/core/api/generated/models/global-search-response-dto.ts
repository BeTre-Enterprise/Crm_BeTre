/* eslint-disable */

import { GlobalSearchEntityType } from '../models/global-search-entity-type';
import { GlobalSearchHitDto } from '../models/global-search-hit-dto';
export interface GlobalSearchResponseDto {
  items: Array<GlobalSearchHitDto>;

  /**
   * Tipos que o usuario nao pode ver, e por isso nem foram consultados. A busca respeita
   * as mesmas capabilities das telas: `search.read` abre a caixa, nao o conteudo.
   */
  skippedForPermission: Array<GlobalSearchEntityType>;
}
