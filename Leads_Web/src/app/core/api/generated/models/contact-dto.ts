/* eslint-disable */

export interface ContactDto {
  additionalEmails?: Array<string>;
  companyId?: string;
  createdAt?: string;
  email?: string | null;
  id?: string;
  isPrimary?: boolean;
  name?: string;
  notes?: string | null;
  ownerUserId?: string | null;
  phone?: string | null;
  rowVersion?: string;
  title?: string | null;
  updatedAt?: string | null;
  whatsApp?: string | null;
}
