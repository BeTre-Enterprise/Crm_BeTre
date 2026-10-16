/* eslint-disable */

/**
 * What the item is, commercially. Until Leads_API#62 every item was quantity × price: a monthly fee, a setup charge and a free pilot became the same thing in the document, and representing a non-financial exchange meant inventing a value — usually zero, which the client reads as "free", the sales team reads as "not charged this time" and the report sums as a R$ 0.00 sale.
 */
export type ProposalItemNature = 'OneTime' | 'Recurring' | 'NonFinancial';

