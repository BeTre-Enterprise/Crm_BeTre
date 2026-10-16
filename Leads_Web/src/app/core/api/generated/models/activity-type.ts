/* eslint-disable */

/**
 * Closed list. `Call`, `Email`, `Meeting`, `Message`, `WhatsApp`, `FollowUp` and `Note` require at least one of companyId/contactId/opportunityId/leadId; `Task`, `Reminder` and `Appointment` may stand alone. Use `customLabel` when the team's wording differs from the type name.
 */
export type ActivityType = 'Call' | 'Email' | 'Meeting' | 'Note' | 'Task' | 'Message' | 'WhatsApp' | 'FollowUp' | 'Reminder' | 'Appointment';

