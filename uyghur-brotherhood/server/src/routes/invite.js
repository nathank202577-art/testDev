import { Router } from 'express';
import { v4 as uuidv4 } from 'uuid';
import crypto from 'crypto';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';

const router = Router();

function generateCode() {
  return crypto.randomBytes(6).toString('hex').toUpperCase(); // e.g. "A3F2B1C9E5D7"
}

// ── POST /api/invite/generate ────────────────────────────────
// Generate (or return existing active) invite code for the current user.
router.post('/generate', requireAuth, async (req, res) => {
  const userId = req.user.id;

  // Check eligibility
  const { rows: userRows } = await pool.query(
    'SELECT can_invite, is_banned FROM users WHERE id = $1', [userId]
  );
  if (!userRows.length || userRows[0].is_banned) {
    return res.status(403).json({ error: 'Account ineligible.' });
  }
  if (!userRows[0].can_invite) {
    return res.status(403).json({ error: 'Account must be 30 days old to generate invite codes.' });
  }

  // Revoke any existing unused unexpired codes for this user (enforce one at a time)
  await pool.query(
    `UPDATE invite_codes
     SET is_revoked = true
     WHERE created_by = $1 AND is_used = false AND is_revoked = false`,
    [userId]
  );

  // Create new code
  const code = generateCode();
  const expiresAt = new Date(Date.now() + 7 * 24 * 60 * 60 * 1000);

  await pool.query(
    `INSERT INTO invite_codes (id, created_by, code, expires_at)
     VALUES ($1, $2, $3, $4)`,
    [uuidv4(), userId, code, expiresAt]
  );

  return res.json({ code, expiresAt });
});

// ── GET /api/invite/mine ─────────────────────────────────────
// Return the current user's active invite code (if any).
router.get('/mine', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    `SELECT code, expires_at FROM invite_codes
     WHERE created_by = $1
       AND is_used = false
       AND is_revoked = false
       AND expires_at > now()
     ORDER BY created_at DESC
     LIMIT 1`,
    [req.user.id]
  );
  return res.json(rows[0] || null);
});

// ── GET /api/invite/validate/:code ───────────────────────────
// Public — check if a code is valid before the signup form submits.
router.get('/validate/:code', async (req, res) => {
  const { rows } = await pool.query(
    `SELECT id FROM invite_codes
     WHERE code = $1 AND is_used = false AND is_revoked = false AND expires_at > now()`,
    [req.params.code]
  );
  return res.json({ valid: rows.length > 0 });
});

export default router;
