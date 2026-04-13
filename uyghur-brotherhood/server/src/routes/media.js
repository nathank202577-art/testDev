import { Router } from 'express';
import multer from 'multer';
import sharp from 'sharp';
import { v4 as uuidv4 } from 'uuid';
import pool from '../db/pool.js';
import { requireAuth } from '../middleware/auth.js';
import { uploadBuffer, getPresignedUrl } from '../utils/s3.js';

const router = Router();

const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const ALLOWED_DOC_TYPES   = ['application/pdf'];
const IMAGE_LIMIT_BYTES   = 10 * 1024 * 1024; // 10 MB
const DOC_LIMIT_BYTES     = 20 * 1024 * 1024; // 20 MB

const upload = multer({
  storage: multer.memoryStorage(),
  limits: { fileSize: DOC_LIMIT_BYTES },
  fileFilter(_req, file, cb) {
    if ([...ALLOWED_IMAGE_TYPES, ...ALLOWED_DOC_TYPES].includes(file.mimetype)) {
      cb(null, true);
    } else {
      cb(new Error('Unsupported file type. Only JPG, PNG, WebP, and PDF allowed.'));
    }
  },
});

// ── POST /api/media/upload ───────────────────────────────────
// Fields: file (multipart), linkedToType (thread|reply|message), linkedToId
router.post('/upload', requireAuth, upload.single('file'), async (req, res) => {
  if (!req.file) return res.status(400).json({ error: 'No file provided.' });

  const { linkedToType, linkedToId } = req.body;
  if (!['thread', 'reply', 'message'].includes(linkedToType) || !linkedToId) {
    return res.status(400).json({ error: 'linkedToType and linkedToId are required.' });
  }

  const mime = req.file.mimetype;
  const isImage = ALLOWED_IMAGE_TYPES.includes(mime);
  const isDoc   = ALLOWED_DOC_TYPES.includes(mime);

  if (isImage && req.file.size > IMAGE_LIMIT_BYTES) {
    return res.status(413).json({ error: 'Image exceeds 10 MB limit.' });
  }

  let buffer = req.file.buffer;
  let extension = isDoc ? 'pdf' : mime.split('/')[1].replace('jpeg', 'jpg');

  if (isImage) {
    // Strip ALL EXIF metadata and re-encode
    buffer = await sharp(buffer)
      .rotate()         // apply orientation then strip it
      .toBuffer();
    // Use sharp's withMetadata(false) approach — default is already no metadata
    buffer = await sharp(buffer)
      .toFormat(extension === 'jpg' ? 'jpeg' : extension)
      .withMetadata({}) // explicitly empty metadata
      .toBuffer();
  }

  const storageKey = await uploadBuffer(
    buffer,
    mime,
    extension
  );

  const mediaId = uuidv4();
  await pool.query(
    `INSERT INTO media (id, uploader_id, storage_key, media_type, linked_to_type, linked_to_id)
     VALUES ($1, $2, $3, $4, $5, $6)`,
    [mediaId, req.user.id, storageKey, isImage ? 'image' : 'document', linkedToType, linkedToId]
  );

  return res.status(201).json({ mediaId, storageKey, mediaType: isImage ? 'image' : 'document' });
});

// ── GET /api/media/:id/url ───────────────────────────────────
// Returns a short-lived pre-signed URL for downloading/viewing.
router.get('/:id/url', requireAuth, async (req, res) => {
  const { rows } = await pool.query(
    'SELECT storage_key, media_type FROM media WHERE id = $1',
    [req.params.id]
  );
  if (!rows.length) return res.status(404).json({ error: 'Media not found.' });

  const url = await getPresignedUrl(rows[0].storage_key);
  return res.json({ url, mediaType: rows[0].media_type });
});

export default router;
