/* eslint-disable */

/**
 * Se a falha pede nova tentativa. Gravado no momento do erro, para que a decisao de
 * retentar nao dependa de reinterpretar uma mensagem de erro depois.
 */
export type DeliveryFailureKind = 'None' | 'Transient' | 'Permanent' | 'Configuration';

