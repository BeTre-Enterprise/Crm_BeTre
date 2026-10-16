/* eslint-disable */

/**
 * How often a recurring term is charged. Custom exists for the contract that does not fit the named ones — every two months, every eighteen — and requires intervalMonths; without it there would be a recurrence with no period, which nothing can add up.
 */
export type OpportunityTermFrequency = 'Monthly' | 'Quarterly' | 'SemiAnnual' | 'Annual' | 'Custom';

