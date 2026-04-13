import jwt from 'jsonwebtoken';

/**
 * Require a valid access token (from Authorization header or httpOnly cookie).
 * Attaches req.user = { id, wolfNumber, isModerator, isBanned }
 */
export function requireAuth(req, res, next) {
  const token =
    req.cookies?.accessToken ||
    req.headers.authorization?.replace('Bearer ', '');

  if (!token) return res.status(401).json({ error: 'Not authenticated' });

  try {
    const payload = jwt.verify(token, process.env.JWT_ACCESS_SECRET);
    req.user = payload;
    next();
  } catch {
    return res.status(401).json({ error: 'Invalid or expired token' });
  }
}

/**
 * Require the authenticated user to be a moderator.
 */
export function requireMod(req, res, next) {
  requireAuth(req, res, () => {
    if (!req.user.isModerator) {
      return res.status(403).json({ error: 'Forbidden' });
    }
    next();
  });
}
