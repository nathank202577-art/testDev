import { Server } from 'socket.io';
import jwt from 'jsonwebtoken';
import pool from '../db/pool.js';
import { containsBlockedWord } from '../middleware/blocklist.js';
import { v4 as uuidv4 } from 'uuid';

// In-memory presence: Map<roomId, Set<socketId>>
const roomPresence = new Map();

function getOnlineCount(roomId) {
  return roomPresence.get(roomId)?.size ?? 0;
}

export function initSocket(server) {
  const io = new Server(server, {
    cors: {
      origin: process.env.CLIENT_ORIGIN,
      credentials: true,
    },
  });

  // ── Auth middleware ────────────────────────────────────────
  io.use((socket, next) => {
    const token =
      socket.handshake.auth?.token ||
      socket.handshake.headers?.cookie
        ?.split(';')
        .find(c => c.trim().startsWith('accessToken='))
        ?.split('=')[1];

    if (!token) return next(new Error('Authentication required'));

    try {
      const payload = jwt.verify(token, process.env.JWT_ACCESS_SECRET);
      socket.user = payload;
      next();
    } catch {
      next(new Error('Invalid token'));
    }
  });

  io.on('connection', (socket) => {
    const { id: userId, wolfNumber } = socket.user;

    // ── join:room ────────────────────────────────────────────
    socket.on('join:room', async ({ roomId, inviteCode }, ack) => {
      try {
        // Verify room exists
        const { rows } = await pool.query(
          'SELECT id, is_public, invite_code FROM rooms WHERE id = $1', [roomId]
        );
        if (!rows.length) return ack?.({ error: 'Room not found.' });

        const room = rows[0];
        if (!room.is_public) {
          if (!inviteCode || room.invite_code !== inviteCode) {
            return ack?.({ error: 'Invalid room invite code.' });
          }
        }

        socket.join(roomId);

        if (!roomPresence.has(roomId)) roomPresence.set(roomId, new Set());
        roomPresence.get(roomId).add(socket.id);

        // Notify room of new count
        io.to(roomId).emit('presence:update', { roomId, count: getOnlineCount(roomId) });

        // Send last 50 messages
        const { rows: msgs } = await pool.query(
          `SELECT m.id, m.body, m.created_at, u.wolf_number
           FROM messages m
           JOIN users u ON u.id = m.author_id
           WHERE m.room_id = $1
           ORDER BY m.created_at DESC
           LIMIT 50`,
          [roomId]
        );
        ack?.({ ok: true, messages: msgs.reverse() });
      } catch (err) {
        console.error('join:room error', err);
        ack?.({ error: 'Server error.' });
      }
    });

    // ── leave:room ───────────────────────────────────────────
    socket.on('leave:room', ({ roomId }) => {
      socket.leave(roomId);
      roomPresence.get(roomId)?.delete(socket.id);
      io.to(roomId).emit('presence:update', { roomId, count: getOnlineCount(roomId) });
    });

    // ── message:send ─────────────────────────────────────────
    socket.on('message:send', async ({ roomId, body }, ack) => {
      if (!body?.trim()) return ack?.({ error: 'Empty message.' });
      if (body.length > 4000) return ack?.({ error: 'Message too long.' });

      if (await containsBlockedWord(body)) {
        return ack?.({ error: 'Message contains prohibited words.' });
      }

      const msgId = uuidv4();
      await pool.query(
        `INSERT INTO messages (id, room_id, author_id, body) VALUES ($1, $2, $3, $4)`,
        [msgId, roomId, userId, body.trim()]
      );

      const outbound = {
        id: msgId,
        roomId,
        wolfNumber,
        body: body.trim(),
        createdAt: new Date().toISOString(),
      };

      io.to(roomId).emit('message:new', outbound);
      ack?.({ ok: true, message: outbound });
    });

    // ── disconnect ───────────────────────────────────────────
    socket.on('disconnect', () => {
      // Remove from all rooms
      for (const [roomId, sockets] of roomPresence.entries()) {
        if (sockets.has(socket.id)) {
          sockets.delete(socket.id);
          io.to(roomId).emit('presence:update', { roomId, count: sockets.size });
        }
      }
    });
  });

  return io;
}
