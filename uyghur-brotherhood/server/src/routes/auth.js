import { Router } from 'express';
import bcrypt from 'bcryptjs';
import jwt from 'jsonwebtoken';
import { v4 as uuidv4 } from 'uuid';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';

const router = Router();

// ── Helpers ──────────────────────────────────────────────────
function signAccess(payload) {
  return jwt.sign(payload, process.env.JWT_ACCESS_SECRET, {
    expiresIn: process.env.JWT_ACCESS_EXPIRES || '15m',
  });
}

function signRefresh(payload) {
  return jwt.sign(payload, process.env.JWT_REFRESH_SECRET, {
    expiresIn: process.env.JWT_REFRESH_EXPIRES || '7d',
  });
}

function setRefreshCookie(res, token) {
  res.cookie('refreshToken', token, {
    httpOnly: true,
    secure: process.env.NODE_ENV === 'production',
    sameSite: 'strict',
    maxAge: 7 * 24 * 60 * 60 * 1000, // 7 days
    path: '/api/auth/refresh',
  });
}

function setAccessCookie(res, token) {
  res.cookie('accessToken', token, {
    httpOnly: true,
    secure: process.env.NODE_ENV === 'production',
    sameSite: 'strict',
    maxAge: 15 * 60 * 1000, // 15 min
    path: '/',
  });
}

function buildTokenPayload(user) {
  return {
    id: user.id,
    wolfNumber: user.wolf_number,
    isModerator: user.is_moderator,
    isBanned: user.is_banned,
  };
}

// ── POST /api/auth/signup ────────────────────────────────────
router.post('/signup', async (req, res) => {
  const { inviteCode, email, password } = req.body;

  if (!inviteCode || !email || !password) {
    return res.status(400).json({ error: 'inviteCode, email, and password are required.' });
  }
  if (password.length < 8) {
    return res.status(400).json({ error: 'Password must be at least 8 characters.' });
  }

  const emailNorm = email.trim().toLowerCase();

  const client = await pool.connect();
  try {
    await client.query('BEGIN');

    // Validate invite code
    const codeRow = await client.query(
      `SELECT * FROM invite_codes
       WHERE code = $1 AND is_used = false AND is_revoked = false AND expires_at > now()`,
      [inviteCode]
    );
    if (codeRow.rows.length === 0) {
      await client.query('ROLLBACK');
      return res.status(400).json({ error: 'Invalid or expired invite code.' });
    }
    const invite = codeRow.rows[0];

    // Check email not already registered
    const emailExists = await client.query(
      'SELECT user_id FROM user_emails WHERE email = $1', [emailNorm]
    );
    if (emailExists.rows.length > 0) {
      await client.query('ROLLBACK');
      return res.status(409).json({ error: 'Email already registered.' });
    }

    // Check if email is banned
    const bannedCheck = await client.query(
      `SELECT u.id FROM users u
       JOIN user_emails ue ON ue.user_id = u.id
       WHERE ue.email = $1 AND u.is_banned = true`,
      [emailNorm]
    );
    if (bannedCheck.rows.length > 0) {
      await client.query('ROLLBACK');
      return res.status(403).json({ error: 'This email is banned.' });
    }

    // Assign next wolf number
    const seqResult = await client.query(`SELECT nextval('wolf_number_seq') AS num`);
    // Ensure it's > current max (in case sequence drifted)
    const maxResult = await client.query('SELECT COALESCE(MAX(wolf_number), 0) AS m FROM users');
    const wolfNumber = Math.max(
      parseInt(seqResult.rows[0].num, 10),
      parseInt(maxResult.rows[0].m, 10) + 1
    );

    const passwordHash = await bcrypt.hash(password, 12);
    const userId = uuidv4();

    await client.query(
      `INSERT INTO users (id, wolf_number, email_hash, password_hash)
       VALUES ($1, $2, $3, $4)`,
      [userId, wolfNumber, 'unused', passwordHash]
    );

    await client.query(
      `INSERT INTO user_emails (user_id, email) VALUES ($1, $2)`,
      [userId, emailNorm]
    );

    // Mark invite used
    await client.query(
      `UPDATE invite_codes SET is_used = true, used_by = $1 WHERE id = $2`,
      [userId, invite.id]
    );

    await client.query('COMMIT');

    const user = { id: userId, wolf_number: wolfNumber, is_moderator: false, is_banned: false };
    const payload = buildTokenPayload(user);
    const accessToken = signAccess(payload);
    const refreshToken = signRefresh({ id: userId });

    setAccessCookie(res, accessToken);
    setRefreshCookie(res, refreshToken);

    return res.status(201).json({
      wolfNumber,
      isModerator: false,
    });
  } catch (err) {
    await client.query('ROLLBACK');
    console.error('Signup error:', err);
    return res.status(500).json({ error: 'Registration failed.' });
  } finally {
    client.release();
  }
});

// ── POST /api/auth/login ─────────────────────────────────────
router.post('/login', async (req, res) => {
  const { email, password } = req.body;
  if (!email || !password) {
    return res.status(400).json({ error: 'Email and password are required.' });
  }

  const emailNorm = email.trim().toLowerCase();

  const { rows } = await pool.query(
    `SELECT u.* FROM users u
     JOIN user_emails ue ON ue.user_id = u.id
     WHERE ue.email = $1`,
    [emailNorm]
  );

  if (rows.length === 0) {
    return res.status(401).json({ error: 'Invalid credentials.' });
  }

  const user = rows[0];

  if (user.is_banned) {
    return res.status(403).json({ error: 'Account is banned.' });
  }

  const valid = await bcrypt.compare(password, user.password_hash);
  if (!valid) {
    return res.status(401).json({ error: 'Invalid credentials.' });
  }

  const payload = buildTokenPayload(user);
  const accessToken = signAccess(payload);
  const refreshToken = signRefresh({ id: user.id });

  setAccessCookie(res, accessToken);
  setRefreshCookie(res, refreshToken);

  return res.json({
    wolfNumber: user.wolf_number,
    isModerator: user.is_moderator,
  });
});

// ── POST /api/auth/refresh ───────────────────────────────────
router.post('/refresh', async (req, res) => {
  const token = req.cookies?.refreshToken;
  if (!token) return res.status(401).json({ error: 'No refresh token.' });

  let payload;
  try {
    payload = jwt.verify(token, process.env.JWT_REFRESH_SECRET);
  } catch {
    return res.status(401).json({ error: 'Invalid refresh token.' });
  }

  const { rows } = await pool.query(
    'SELECT * FROM users WHERE id = $1', [payload.id]
  );
  if (rows.length === 0 || rows[0].is_banned) {
    return res.status(401).json({ error: 'Account not found or banned.' });
  }

  const user = rows[0];
  const newAccess = signAccess(buildTokenPayload(user));
  setAccessCookie(res, newAccess);

  return res.json({ ok: true });
});

// ── POST /api/auth/logout ────────────────────────────────────
router.post('/logout', (req, res) => {
  res.clearCookie('accessToken', { path: '/' });
  res.clearCookie('refreshToken', { path: '/api/auth/refresh' });
  return res.json({ ok: true });
});

// ── GET /api/auth/me ─────────────────────────────────────────
router.get('/me', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT wolf_number, is_moderator, can_invite FROM users WHERE id = $1',
    [req.user.id]
  );
  if (rows.length === 0) return res.status(404).json({ error: 'Not found.' });
  return res.json(rows[0]);
});

export default router;
