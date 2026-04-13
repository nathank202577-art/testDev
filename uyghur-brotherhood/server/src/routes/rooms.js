import { Router } from 'express';
import { v4 as uuidv4 } from 'uuid';
import crypto from 'crypto';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';

const router = Router();

// ── GET /api/rooms ───────────────────────────────────────────
// List public rooms
router.get('/', requireAuth, async (_req, res) => {
  const { rows } = await pool.query(
    `SELECT id, name, is_public, created_at FROM rooms WHERE is_public = true ORDER BY name`
  );
  return res.json(rows);
});

// ── POST /api/rooms ──────────────────────────────────────────
// Create a private room
router.post('/', requireAuth, async (req, res) => {
  const { name } = req.body;
  if (!name?.trim()) return res.status(400).json({ error: 'name is required.' });

  const inviteCode = crypto.randomBytes(5).toString('hex').toUpperCase();
  const id = uuidv4();

  await pool.query(
    `INSERT INTO rooms (id, name, is_public, invite_code, created_by)
     VALUES ($1, $2, false, $3, $4)`,
    [id, name.trim(), inviteCode, req.user.id]
  );

  return res.status(201).json({ id, name: name.trim(), inviteCode });
});

// ── GET /api/rooms/:id ───────────────────────────────────────
router.get('/:id', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT id, name, is_public, created_at FROM rooms WHERE id = $1',
    [req.params.id]
  );
  if (!rows.length) return res.status(404).json({ error: 'Room not found.' });
  return res.json(rows[0]);
});

// ── GET /api/rooms/join/:inviteCode ──────────────────────────
// Resolve a private room invite code → room id
router.get('/join/:inviteCode', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT id, name FROM rooms WHERE invite_code = $1',
    [req.params.inviteCode]
  );
  if (!rows.length) return res.status(404).json({ error: 'Invalid room invite code.' });
  return res.json(rows[0]);
});

export default router;
