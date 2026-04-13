-- ============================================================
-- Uyghur Brotherhood — Full PostgreSQL Schema
-- ============================================================

CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ── Users ────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS users (
  id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  wolf_number     INTEGER     UNIQUE NOT NULL,
  email_hash      VARCHAR     UNIQUE NOT NULL,  -- bcrypt hash of lowercased email
  password_hash   VARCHAR     NOT NULL,
  created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
  is_banned       BOOLEAN     NOT NULL DEFAULT false,
  is_moderator    BOOLEAN     NOT NULL DEFAULT false,
  can_invite      BOOLEAN     NOT NULL DEFAULT false
);

CREATE SEQUENCE IF NOT EXISTS wolf_number_seq START 1;

-- ── Invite Codes ─────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS invite_codes (
  id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  created_by  UUID        NOT NULL REFERENCES users(id),
  code        VARCHAR     UNIQUE NOT NULL,
  used_by     UUID        REFERENCES users(id),
  created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
  expires_at  TIMESTAMPTZ NOT NULL,
  is_used     BOOLEAN     NOT NULL DEFAULT false,
  is_revoked  BOOLEAN     NOT NULL DEFAULT false
);

-- ── Threads ──────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS threads (
  id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  author_id   UUID        NOT NULL REFERENCES users(id),
  category    VARCHAR     NOT NULL CHECK (category IN ('Culture','News','Family','Diaspora','Support','Language')),
  title       VARCHAR(300) NOT NULL,
  body        TEXT        NOT NULL,
  upvotes     INTEGER     NOT NULL DEFAULT 0,
  created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
  is_deleted  BOOLEAN     NOT NULL DEFAULT false
);

-- ── Replies ──────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS replies (
  id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  thread_id       UUID        NOT NULL REFERENCES threads(id),
  parent_reply_id UUID        REFERENCES replies(id),
  author_id       UUID        NOT NULL REFERENCES users(id),
  body            TEXT        NOT NULL,
  upvotes         INTEGER     NOT NULL DEFAULT 0,
  created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
  is_deleted      BOOLEAN     NOT NULL DEFAULT false
);

-- Enforce max 2-level nesting via trigger
CREATE OR REPLACE FUNCTION check_reply_depth()
RETURNS TRIGGER AS $$
DECLARE
  parent_parent UUID;
BEGIN
  IF NEW.parent_reply_id IS NOT NULL THEN
    SELECT parent_reply_id INTO parent_parent
    FROM replies WHERE id = NEW.parent_reply_id;
    IF parent_parent IS NOT NULL THEN
      RAISE EXCEPTION 'Reply nesting limited to 2 levels';
    END IF;
  END IF;
  RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS enforce_reply_depth ON replies;
CREATE TRIGGER enforce_reply_depth
  BEFORE INSERT ON replies
  FOR EACH ROW EXECUTE FUNCTION check_reply_depth();

-- ── Upvote tracking (prevent double-voting) ──────────────────
CREATE TABLE IF NOT EXISTS thread_upvotes (
  user_id   UUID NOT NULL REFERENCES users(id),
  thread_id UUID NOT NULL REFERENCES threads(id),
  PRIMARY KEY (user_id, thread_id)
);

CREATE TABLE IF NOT EXISTS reply_upvotes (
  user_id  UUID NOT NULL REFERENCES users(id),
  reply_id UUID NOT NULL REFERENCES replies(id),
  PRIMARY KEY (user_id, reply_id)
);

-- ── Rooms ────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS rooms (
  id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  name        VARCHAR     NOT NULL,
  is_public   BOOLEAN     NOT NULL DEFAULT true,
  invite_code VARCHAR     UNIQUE,
  created_by  UUID        NOT NULL REFERENCES users(id),
  created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ── Messages ─────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS messages (
  id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  room_id     UUID        NOT NULL REFERENCES rooms(id),
  author_id   UUID        NOT NULL REFERENCES users(id),
  body        TEXT,
  created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ── Media ────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS media (
  id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  uploader_id     UUID        NOT NULL REFERENCES users(id),
  storage_key     VARCHAR     NOT NULL,
  media_type      VARCHAR     NOT NULL CHECK (media_type IN ('image','document')),
  linked_to_type  VARCHAR     NOT NULL CHECK (linked_to_type IN ('thread','reply','message')),
  linked_to_id    UUID        NOT NULL,
  created_at      TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ── Reports ──────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS reports (
  id            UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  reporter_id   UUID        NOT NULL REFERENCES users(id),
  content_type  VARCHAR     NOT NULL CHECK (content_type IN ('thread','reply','message')),
  content_id    UUID        NOT NULL,
  reason        TEXT        NOT NULL,
  created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
  is_resolved   BOOLEAN     NOT NULL DEFAULT false
);

-- ── Blocklist Words ──────────────────────────────────────────
CREATE TABLE IF NOT EXISTS blocklist_words (
  id    UUID    PRIMARY KEY DEFAULT gen_random_uuid(),
  word  VARCHAR UNIQUE NOT NULL
);

-- ── Indexes ──────────────────────────────────────────────────
CREATE INDEX IF NOT EXISTS idx_threads_category   ON threads(category) WHERE is_deleted = false;
CREATE INDEX IF NOT EXISTS idx_threads_created_at ON threads(created_at DESC) WHERE is_deleted = false;
CREATE INDEX IF NOT EXISTS idx_replies_thread     ON replies(thread_id) WHERE is_deleted = false;
CREATE INDEX IF NOT EXISTS idx_messages_room      ON messages(room_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_messages_created   ON messages(created_at);
CREATE INDEX IF NOT EXISTS idx_invite_codes_code  ON invite_codes(code);
CREATE INDEX IF NOT EXISTS idx_reports_resolved   ON reports(is_resolved, created_at DESC);
