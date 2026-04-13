import pool from '../db/pool.js';

/**
 * Check text against the blocklist_words table.
 * Returns true if a blocked word is found.
 */
export async function containsBlockedWord(text) {
  if (!text) return false;
  const lower = text.toLowerCase();
  const { rows } = await pool.query('SELECT word FROM blocklist_words');
  return rows.some(({ word }) => lower.includes(word.toLowerCase()));
}

/**
 * Express middleware factory — checks req.body fields against the blocklist.
 * Usage: app.use(checkBlocklist(['title', 'body']))
 */
export function checkBlocklist(fields) {
  return async (req, res, next) => {
    for (const field of fields) {
      if (req.body[field] && await containsBlockedWord(req.body[field])) {
        return res.status(422).json({ error: 'Content contains prohibited words.' });
      }
    }
    next();
  };
}
