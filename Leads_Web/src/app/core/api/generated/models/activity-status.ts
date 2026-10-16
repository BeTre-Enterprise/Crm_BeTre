/* eslint-disable */

/**
 * `Open` and `InProgress` both count as open for agenda and overdue queries. `Cancelled` means the activity will not happen; it is distinct from deleting the record.
 */
export type ActivityStatus = 'Open' | 'Done' | 'InProgress' | 'Cancelled';

