import 'dotenv/config';
import express from 'express';
import http from 'http';
import cors from 'cors';
import helmet from 'helmet';
import cookieParser from 'cookie-parser';

import { initSocket } from './sockets/index.js';
import { startCrons } from './cron/index.js';

import authRouter from './routes/auth.js';
import inviteRouter from './routes/invite.js';
import threadsRouter from './routes/threads.js';
import repliesRouter from './routes/replies.js';
import roomsRouter from './routes/rooms.js';
import mediaRouter from './routes/media.js';
import reportsRouter from './routes/reports.js';
import adminRouter from './routes/admin.js';

const app = express();
const server = http.createServer(app);

// ── Security ─────────────────────────────────────────────────
app.use(helmet());
app.use(cors({
  origin: process.env.CLIENT_ORIGIN,
  credentials: true,
}));
app.use(express.json({ limit: '1mb' }));
app.use(cookieParser());

// ── Routes ───────────────────────────────────────────────────
app.use('/api/auth',    authRouter);
app.use('/api/invite',  inviteRouter);
app.use('/api/threads', threadsRouter);
app.use('/api/replies', repliesRouter);
app.use('/api/rooms',   roomsRouter);
app.use('/api/media',   mediaRouter);
app.use('/api/reports', reportsRouter);
app.use('/api/admin',   adminRouter);

app.get('/api/health', (_req, res) => res.json({ ok: true }));

// ── Socket.io ────────────────────────────────────────────────
initSocket(server);

// ── Cron jobs ────────────────────────────────────────────────
startCrons();

// ── Start ────────────────────────────────────────────────────
const PORT = process.env.PORT || 4000;
server.listen(PORT, () => {
  console.log(`Server listening on port ${PORT}`);
});
