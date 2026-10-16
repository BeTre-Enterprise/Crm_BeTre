/* eslint-disable */

export interface ContactUpsertRequest {

  /**
   * Outros enderecos do mesmo contato. `ContactDto` sempre devolveu esta lista, e o
   * endpoint sempre a aceitou — o contrato e que nao a descrevia, e o cliente gerado
   * do Web ficava sem o campo. A tela mandava assim mesmo, num objeto sem anotacao de
   * tipo: funcionava, e nenhuma compilacao teria avisado no dia em que parasse.
   */
  additionalEmails?: Array<string> | null;
  companyId: string;
  email?: string | null;
  isPrimary?: boolean;
  name: string;
  notes?: string | null;
  ownerUserId?: string | null;
  phone?: string | null;

  /**
   * Optional optimistic concurrency token for updates.
   */
  rowVersion?: string | null;
  title?: string | null;
  whatsApp?: string | null;
}
