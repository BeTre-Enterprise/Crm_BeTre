/* eslint-disable */

/**
 * The person's role in this deal — not their job title, which is Contact.title and does not change from deal to deal. The same director sponsors one project and merely influences another, and that difference decides who to call when the deal stalls.
 */
export type OpportunityStakeholderRole = 'DecisionMaker' | 'Influencer' | 'User' | 'Sponsor' | 'Technical' | 'Procurement' | 'Other';

