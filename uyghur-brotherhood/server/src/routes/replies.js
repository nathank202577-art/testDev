import { Router } from 'express';
import { v4 as uuidv4 } from 'uuid';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';
import { checkBlocklist } from '../middleware/blocklist.js';

const router = Router();

// ── POST /api/replies ────────────────────────────────────────
router.post('/', requireAuth, checkBlocklist(['body']), async (req, res) => {
  const { threadId, parentReplyId, body } = req.body;
  if (!threadId || !body?.trim()) {
    return res.status(400).json({ error: 'threadId and body are required.' });
  }

  // Confirm thread exists
  const { rows: threadRows } = await pool.query(
    'SELECT id FROM threads WHERE id = $1 AND is_deleted = false', [threadId]
  );
  if (!threadRows.length) return res.status(404).json({ error: 'Thread not found.' });

  // Nesting validation (DB trigger handles it, but fail gracefully here)
  if (parentReplyId) {
    const { rows: parentRows } = await pool.query(
      'SELECT parent_reply_id FROM replies WHERE id = $1 AND is_deleted = false', [parentReplyId]
    );
    if (!parentRows.length) return res.status(404).json({ error: 'Parent reply not found.' });
    if (parentRows[0].parent_reply_id) {
      return res.status(400).json({ error: 'Maximum reply depth (2 levels) reached.' });
    }
  }

  const id = uuidv4();
  await pool.query(
    `INSERT INTO replies (id, thread_id, parent_reply_id, author_id, body)
     VALUES ($1, $2, $3, $4, $5)`,
    [id, threadId, parentReplyId || null, req.user.id, body.trim()]
  );

  const { rows } = await pool.query(
    `SELECT r.*, u.wolf_number FROM replies r
     JOIN users u ON u.id = r.author_id
     WHERE r.id = $1`,
    [id]
  );

  return res.status(201).json(rows[0]);
});

// ── DELETE /api/replies/:id ──────────────────────────────────
router.delete('/:id', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT author_id FROM replies WHERE id = $1 AND is_deleted = false', [req.params.id]
  );
  if (!rows.length) return res.status(404).json({ error: 'Reply not found.' });

  const isOwner = rows[0].author_id === req.user.id;
  const isMod = req.user.isModerator;
  if (!isOwner && !isMod) return res.status(403).json({ error: 'Forbidden.' });

  await pool.query('UPDATE replies SET is_deleted = true WHERE id = $1', [req.params.id]);
  return res.json({ ok: true });
});

// ── POST /api/replies/:id/upvote ─────────────────────────────
router.post('/:id/upvote', requireAuth, async (req, res) => {
  const client = await pool.connect();
  try {
    await client.query('BEGIN');
    const result = await client.query(
      `INSERT INTO reply_upvotes (user_id, reply_id) VALUES ($1, $2) ON CONFLICT DO NOTHING`,
      [req.user.id, req.params.id]
    );
    if (result.rowCount > 0) {
      await client.query(
        'UPDATE replies SET upvotes = upvotes + 1 WHERE id = $1', [req.params.id]
      );
    }
    await client.query('COMMIT');
    const { rows } = await pool.query('SELECT upvotes FROM replies WHERE id = $1', [req.params.id]);
    return res.json({ upvotes: rows[0]?.upvotes ?? 0 });
  } catch {
    await client.query('ROLLBACK');
    return res.status(500).json({ error: 'Upvote failed.' });
  } finally {
    client.release();
  }
});

export default router;
