/* eslint-disable */

import { LeadWhatsAppMessage } from '../models/lead-whats-app-message';

/**
 * WhatsApp conversation of the lead. `available` is false when the lead did not come from the BeTre number. Free-text replies are only allowed while `windowOpen` (24 h after the client's last message).
 */
export interface LeadWhatsAppStatus {
  available: boolean;
  botEnabled: boolean;
  messages: Array<LeadWhatsAppMessage>;
  optedOut: boolean;
  phoneSuffix?: string | null;
  windowEndsAt?: string | null;
  windowOpen: boolean;
}
