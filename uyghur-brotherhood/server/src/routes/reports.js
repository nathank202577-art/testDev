import { Router } from 'express';
import { v4 as uuidv4 } from 'uuid';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';

const router = Router();

// ── POST /api/reports ────────────────────────────────────────
router.post('/', requireAuth, async (req, res) => {
  const { contentType, contentId, reason } = req.body;
  if (!['thread', 'reply', 'message'].includes(contentType) || !contentId || !reason?.trim()) {
    return res.status(400).json({ error: 'contentType, contentId, and reason are required.' });
  }

  await pool.query(
    `INSERT INTO reports (id, reporter_id, content_type, content_id, reason)
     VALUES ($1, $2, $3, $4, $5)`,
    [uuidv4(), req.user.id, contentType, contentId, reason.trim()]
  );

  return res.status(201).json({ ok: true });
});

export default router;
