/* eslint-disable */

/**
 * `Expired` is derived, never stored: expiring happens on its own the moment the date passes. `Cancelled` is the opposite and therefore stored — the company withdrew the proposal, with an actor, a reason and an instant. It is not `Rejected`: rejection is the client's answer, and recording one they never gave makes the loss report count a refusal where there was a withdrawal of ours.
 */
export type ProposalStatus = 'Draft' | 'Sent' | 'Accepted' | 'Rejected' | 'Expired' | 'Cancelled';

