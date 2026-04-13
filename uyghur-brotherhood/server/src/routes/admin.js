import { Router } from 'express';
import pool from '../db/pool.js';
import { requireMod } from '../middleware/auth.js';
import { v4 as uuidv4 } from 'uuid';

const router = Router();

// All admin routes require moderator role
router.use(requireMod);

// ── GET /api/admin/reports ───────────────────────────────────
router.get('/reports', async (req, res) => {
  const showResolved = req.query.resolved === 'true';
  const { rows } = await pool.query(
    `SELECT r.id, r.content_type, r.content_id, r.reason, r.created_at, r.is_resolved,
            u.wolf_number AS reporter_wolf
     FROM reports r
     JOIN users u ON u.id = r.reporter_id
     WHERE r.is_resolved = $1
     ORDER BY r.created_at DESC`,
    [showResolved]
  );
  return res.json(rows);
});

// ── POST /api/admin/reports/:id/resolve ──────────────────────
router.post('/reports/:id/resolve', async (req, res) => {
  await pool.query('UPDATE reports SET is_resolved = true WHERE id = $1', [req.params.id]);
  return res.json({ ok: true });
});

// ── POST /api/admin/ban/:userId ──────────────────────────────
router.post('/ban/:userId', async (req, res) => {
  const client = await pool.connect();
  try {
    await client.query('BEGIN');

    // Ban user
    await client.query('UPDATE users SET is_banned = true WHERE id = $1', [req.params.userId]);

    // Revoke all unused invite codes
    await client.query(
      `UPDATE invite_codes SET is_revoked = true
       WHERE created_by = $1 AND is_used = false AND is_revoked = false`,
      [req.params.userId]
    );

    await client.query('COMMIT');
    return res.json({ ok: true });
  } catch (err) {
    await client.query('ROLLBACK');
    return res.status(500).json({ error: 'Ban failed.' });
  } finally {
    client.release();
  }
});

// ── POST /api/admin/unban/:userId ────────────────────────────
router.post('/unban/:userId', async (req, res) => {
  await pool.query('UPDATE users SET is_banned = false WHERE id = $1', [req.params.userId]);
  return res.json({ ok: true });
});

// ── POST /api/admin/mod/:userId ──────────────────────────────
// Wolf-1 only: grant moderator role
router.post('/mod/:userId', async (req, res) => {
  if (req.user.wolfNumber !== 1) {
    return res.status(403).json({ error: 'Only Wolf-1 can assign moderators.' });
  }
  await pool.query('UPDATE users SET is_moderator = true WHERE id = $1', [req.params.userId]);
  return res.json({ ok: true });
});

// ── POST /api/admin/unmod/:userId ────────────────────────────
router.post('/unmod/:userId', async (req, res) => {
  if (req.user.wolfNumber !== 1) {
    return res.status(403).json({ error: 'Only Wolf-1 can remove moderators.' });
  }
  await pool.query('UPDATE users SET is_moderator = false WHERE id = $1', [req.params.userId]);
  return res.json({ ok: true });
});

// ── GET /api/admin/users ─────────────────────────────────────
router.get('/users', async (req, res) => {
  const { q } = req.query;
  let query = `SELECT id, wolf_number, is_banned, is_moderator, can_invite, created_at
               FROM users ORDER BY wolf_number`;
  const params = [];
  if (q) {
    query = `SELECT id, wolf_number, is_banned, is_moderator, can_invite, created_at
             FROM users WHERE wolf_number::text LIKE $1 ORDER BY wolf_number`;
    params.push(`%${q}%`);
  }
  const { rows } = await pool.query(query, params);
  return res.json(rows);
});

// ── GET /api/admin/blocklist ─────────────────────────────────
router.get('/blocklist', async (_req, res) => {
  const { rows } = await pool.query('SELECT id, word FROM blocklist_words ORDER BY word');
  return res.json(rows);
});

// ── POST /api/admin/blocklist ────────────────────────────────
router.post('/blocklist', async (req, res) => {
  const { word } = req.body;
  if (!word?.trim()) return res.status(400).json({ error: 'word is required.' });
  await pool.query(
    'INSERT INTO blocklist_words (id, word) VALUES ($1, $2) ON CONFLICT DO NOTHING',
    [uuidv4(), word.trim().toLowerCase()]
  );
  return res.status(201).json({ ok: true });
});

// ── DELETE /api/admin/blocklist/:id ──────────────────────────
router.delete('/blocklist/:id', async (req, res) => {
  await pool.query('DELETE FROM blocklist_words WHERE id = $1', [req.params.id]);
  return res.json({ ok: true });
});

export default router;
