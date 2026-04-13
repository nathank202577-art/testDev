import { Router } from 'express';
import { v4 as uuidv4 } from 'uuid';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';
import { checkBlocklist } from '../middleware/blocklist.js';

const router = Router();
const PAGE_SIZE = 20;
const VALID_CATEGORIES = ['Culture', 'News', 'Family', 'Diaspora', 'Support', 'Language'];

// ── GET /api/threads ─────────────────────────────────────────
// List threads, optionally filtered by category, paginated.
router.get('/', requireAuth, async (req, res) => {
  const page = Math.max(1, parseInt(req.query.page) || 1);
  const offset = (page - 1) * PAGE_SIZE;
  const category = req.query.category;

  let whereClause = 'WHERE t.is_deleted = false';
  const params = [];

  if (category && VALID_CATEGORIES.includes(category)) {
    params.push(category);
    whereClause += ` AND t.category = $${params.length}`;
  }

  params.push(PAGE_SIZE);
  params.push(offset);

  const { rows } = await pool.query(
    `SELECT
       t.id,
       t.category,
       t.title,
       t.upvotes,
       t.created_at,
       u.wolf_number,
       (SELECT COUNT(*) FROM replies r WHERE r.thread_id = t.id AND r.is_deleted = false)::int AS reply_count,
       EXISTS(
         SELECT 1 FROM thread_upvotes tu
         WHERE tu.thread_id = t.id AND tu.user_id = $${params.length - 1}
       ) AS has_upvoted
     FROM threads t
     JOIN users u ON u.id = t.author_id
     ${whereClause}
     ORDER BY t.created_at DESC
     LIMIT $${params.length - 1} OFFSET $${params.length}`,
    [req.user.id, ...params]
  );

  // Count total for pagination
  const countParams = category && VALID_CATEGORIES.includes(category) ? [category] : [];
  const countWhere = category && VALID_CATEGORIES.includes(category)
    ? 'WHERE is_deleted = false AND category = $1'
    : 'WHERE is_deleted = false';
  const { rows: countRows } = await pool.query(
    `SELECT COUNT(*)::int AS total FROM threads ${countWhere}`, countParams
  );

  return res.json({
    threads: rows,
    total: countRows[0].total,
    page,
    pageSize: PAGE_SIZE,
    totalPages: Math.ceil(countRows[0].total / PAGE_SIZE),
  });
});

// ── POST /api/threads ────────────────────────────────────────
router.post('/', requireAuth, checkBlocklist(['title', 'body']), async (req, res) => {
  const { category, title, body } = req.body;

  if (!category || !title || !body) {
    return res.status(400).json({ error: 'category, title, and body are required.' });
  }
  if (!VALID_CATEGORIES.includes(category)) {
    return res.status(400).json({ error: 'Invalid category.' });
  }
  if (title.trim().length < 3 || title.trim().length > 300) {
    return res.status(400).json({ error: 'Title must be 3-300 characters.' });
  }

  const id = uuidv4();
  await pool.query(
    `INSERT INTO threads (id, author_id, category, title, body)
     VALUES ($1, $2, $3, $4, $5)`,
    [id, req.user.id, category, title.trim(), body.trim()]
  );

  return res.status(201).json({ id });
});

// ── GET /api/threads/:id ─────────────────────────────────────
router.get('/:id', requireAuth, async (req, res) => {
  const { rows: threadRows } = await pool.query(
    `SELECT t.*, u.wolf_number,
       EXISTS(
         SELECT 1 FROM thread_upvotes tu WHERE tu.thread_id = t.id AND tu.user_id = $2
       ) AS has_upvoted
     FROM threads t
     JOIN users u ON u.id = t.author_id
     WHERE t.id = $1 AND t.is_deleted = false`,
    [req.params.id, req.user.id]
  );
  if (!threadRows.length) return res.status(404).json({ error: 'Thread not found.' });
  const thread = threadRows[0];

  // Load replies (up to 2 levels)
  const { rows: replyRows } = await pool.query(
    `SELECT r.*, u.wolf_number,
       EXISTS(
         SELECT 1 FROM reply_upvotes ru WHERE ru.reply_id = r.id AND ru.user_id = $2
       ) AS has_upvoted
     FROM replies r
     JOIN users u ON u.id = r.author_id
     WHERE r.thread_id = $1 AND r.is_deleted = false
     ORDER BY r.created_at ASC`,
    [req.params.id, req.user.id]
  );

  // Load media for thread
  const { rows: mediaRows } = await pool.query(
    `SELECT id, storage_key, media_type FROM media
     WHERE linked_to_type = 'thread' AND linked_to_id = $1`,
    [req.params.id]
  );

  return res.json({ thread, replies: replyRows, media: mediaRows });
});

// ── DELETE /api/threads/:id ──────────────────────────────────
router.delete('/:id', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT author_id FROM threads WHERE id = $1 AND is_deleted = false',
    [req.params.id]
  );
  if (!rows.length) return res.status(404).json({ error: 'Thread not found.' });

  const isMod = req.user.isModerator;
  const isOwner = rows[0].author_id === req.user.id;
  if (!isOwner && !isMod) {
    return res.status(403).json({ error: 'Forbidden.' });
  }

  await pool.query('UPDATE threads SET is_deleted = true WHERE id = $1', [req.params.id]);
  return res.json({ ok: true });
});

// ── POST /api/threads/:id/upvote ─────────────────────────────
router.post('/:id/upvote', requireAuth, async (req, res) => {
  const client = await pool.connect();
  try {
    await client.query('BEGIN');

    // Try insert; ignore if already upvoted
    const result = await client.query(
      `INSERT INTO thread_upvotes (user_id, thread_id) VALUES ($1, $2) ON CONFLICT DO NOTHING`,
      [req.user.id, req.params.id]
    );

    if (result.rowCount > 0) {
      await client.query(
        'UPDATE threads SET upvotes = upvotes + 1 WHERE id = $1',
        [req.params.id]
      );
    }

    await client.query('COMMIT');
    const { rows } = await pool.query('SELECT upvotes FROM threads WHERE id = $1', [req.params.id]);
    return res.json({ upvotes: rows[0]?.upvotes ?? 0 });
  } catch (err) {
    await client.query('ROLLBACK');
    return res.status(500).json({ error: 'Upvote failed.' });
  } finally {
    client.release();
  }
});

export default router;
