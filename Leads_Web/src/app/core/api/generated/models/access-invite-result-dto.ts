/* eslint-disable */

/**
 * Outcome of an invite or an administrator-initiated password reset. The link itself is not returned: it belongs to the account owner, by email.
 */
export interface AccessInviteResultDto {
  email: string;
  expiresAt: string;

  /**
   * Active sessions terminated by the reset.
   */
  revokedSessions: number;
  userId: string;
}
