import cron from 'node-cron';
import pool from '../db/pool.js';

export function startCrons() {
  // ── Nightly: delete messages older than 30 days ───────────
  cron.schedule('0 2 * * *', async () => {
    try {
      const result = await pool.query(
        `DELETE FROM messages WHERE created_at < now() - INTERVAL '30 days'`
      );
      console.log(`[cron] Deleted ${result.rowCount} old messages.`);
    } catch (err) {
      console.error('[cron] Message cleanup failed:', err.message);
    }
  });

  // ── Every hour: grant can_invite to accounts older than 30 days ──
  cron.schedule('0 * * * *', async () => {
    try {
      const result = await pool.query(
        `UPDATE users
         SET can_invite = true
         WHERE can_invite = false
           AND is_banned = false
           AND created_at < now() - INTERVAL '30 days'`
      );
      if (result.rowCount > 0) {
        console.log(`[cron] Granted can_invite to ${result.rowCount} users.`);
      }
    } catch (err) {
      console.error('[cron] can_invite grant failed:', err.message);
    }
  });

  // ── Every hour: revoke expired invite codes ───────────────
  cron.schedule('15 * * * *', async () => {
    try {
      const result = await pool.query(
        `UPDATE invite_codes
         SET is_revoked = true
         WHERE is_used = false AND is_revoked = false AND expires_at < now()`
      );
      if (result.rowCount > 0) {
        console.log(`[cron] Revoked ${result.rowCount} expired invite codes.`);
      }
    } catch (err) {
      console.error('[cron] Invite code expiry failed:', err.message);
    }
  });

  console.log('[cron] Scheduled jobs started.');
}
