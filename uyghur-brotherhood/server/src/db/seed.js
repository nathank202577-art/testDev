/**
 * Seed script — creates Wolf-1 (the founding admin).
 * Run once: npm run seed
 * Uses WOLF1_EMAIL and WOLF1_PASSWORD from .env
 */
import { readFileSync } from 'fs';
import { fileURLToPath } from 'url';
import path from 'path';
import bcrypt from 'bcryptjs';
import { v4 as uuidv4 } from 'uuid';
import dotenv from 'dotenv';
import pool from './pool.js';

dotenv.config();

const __dirname = path.dirname(fileURLToPath(import.meta.url));

async function seed() {
  const client = await pool.connect();
  try {
    await client.query('BEGIN');

    // Apply schema
    const schemaSql = readFileSync(path.join(__dirname, 'schema.sql'), 'utf8');
    await client.query(schemaSql);

    // Seed public rooms
    const publicRooms = ['General', 'Diaspora', 'News', 'Language', 'Support'];
    const tempUserId = uuidv4(); // placeholder — will replace below

    // Check if Wolf-1 already exists
    const existing = await client.query('SELECT id FROM users WHERE wolf_number = 1');
    let wolf1Id;

    if (existing.rows.length > 0) {
      wolf1Id = existing.rows[0].id;
      console.log('Wolf-1 already exists, skipping user creation.');
    } else {
      const email = process.env.WOLF1_EMAIL;
      const password = process.env.WOLF1_PASSWORD;
      if (!email || !password) {
        throw new Error('WOLF1_EMAIL and WOLF1_PASSWORD must be set in .env');
      }

      const emailHash = await bcrypt.hash(email.toLowerCase(), 12);
      const passwordHash = await bcrypt.hash(password, 12);
      wolf1Id = uuidv4();

      await client.query(
        `INSERT INTO users (id, wolf_number, email_hash, password_hash, is_moderator, can_invite)
         VALUES ($1, 1, $2, $3, true, true)`,
        [wolf1Id, emailHash, passwordHash]
      );

      // Store plaintext email separately in a secure env-only way —
      // we need it for login. We store it as a separate lookup table.
      // Actually we store the email hashed for privacy but need to look it up.
      // We'll use a separate email index table.
      await client.query(
        `CREATE TABLE IF NOT EXISTS user_emails (
           user_id UUID PRIMARY KEY REFERENCES users(id),
           email   VARCHAR UNIQUE NOT NULL
         )`
      );
      await client.query(
        `INSERT INTO user_emails (user_id, email) VALUES ($1, $2)`,
        [wolf1Id, email.toLowerCase()]
      );

      console.log(`Wolf-1 created: id=${wolf1Id}`);
    }

    // Ensure email lookup table exists
    await client.query(
      `CREATE TABLE IF NOT EXISTS user_emails (
         user_id UUID PRIMARY KEY REFERENCES users(id),
         email   VARCHAR UNIQUE NOT NULL
       )`
    );

    // Seed public rooms (idempotent)
    for (const name of publicRooms) {
      const exists = await client.query('SELECT id FROM rooms WHERE name = $1 AND is_public = true', [name]);
      if (exists.rows.length === 0) {
        await client.query(
          `INSERT INTO rooms (id, name, is_public, created_by) VALUES ($1, $2, true, $3)`,
          [uuidv4(), name, wolf1Id]
        );
        console.log(`Created public room: ${name}`);
      }
    }

    await client.query('COMMIT');
    console.log('Seed complete.');
  } catch (err) {
    await client.query('ROLLBACK');
    console.error('Seed failed:', err);
    process.exit(1);
  } finally {
    client.release();
    await pool.end();
  }
}

seed();
