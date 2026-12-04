/* eslint-disable */

/**
 * WhatsApp message registered on the lead (activities of type WhatsApp). `in` came from the client, `out` was sent by the team.
 */
export interface LeadWhatsAppMessage {
  at: string;
  authorName?: string | null;
  direction: 'in' | 'out';
  failed: boolean;
  id: string;
  text: string;
}
