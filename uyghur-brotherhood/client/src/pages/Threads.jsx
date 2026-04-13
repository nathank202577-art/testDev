import { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../hooks/useApi';

const CATEGORIES = ['All', 'Culture', 'News', 'Family', 'Diaspora', 'Support', 'Language'];

function timeAgo(iso) {
  const secs = Math.floor((Date.now() - new Date(iso)) / 1000);
  if (secs < 60) return `${secs}s ago`;
  if (secs < 3600) return `${Math.floor(secs / 60)}m ago`;
  if (secs < 86400) return `${Math.floor(secs / 3600)}h ago`;
  return `${Math.floor(secs / 86400)}d ago`;
}

export default function Threads() {
  const [category, setCategory] = useState('All');
  const [page, setPage] = useState(1);
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setLoading(true);
    const params = new URLSearchParams({ page });
    if (category !== 'All') params.set('category', category);
    api(`/api/threads?${params}`)
      .then(r => r.json())
      .then(d => { setData(d); setLoading(false); })
      .catch(() => setLoading(false));
  }, [category, page]);

  const handleCat = cat => { setCategory(cat); setPage(1); };

  return (
    <div className="space-y-5">
      {/* Header */}
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-bold">Threads</h1>
        <Link to="/threads/new" className="btn-primary">+ New Thread</Link>
      </div>

      {/* Category tabs */}
      <div className="flex flex-wrap gap-2">
        {CATEGORIES.map(c => (
          <button
            key={c}
            onClick={() => handleCat(c)}
            className={`text-sm px-3 py-1 rounded font-medium transition-colors ${
              category === c
                ? 'bg-gold text-white'
                : 'bg-navy/10 dark:bg-cream/10 hover:bg-gold/20'
            }`}
          >
            {c}
          </button>
        ))}
      </div>

      {/* Thread list */}
      {loading ? (
        <div className="text-center py-10 text-navy/40 dark:text-cream/40">Loading…</div>
      ) : !data?.threads.length ? (
        <div className="text-center py-10 text-navy/40 dark:text-cream/40">No threads yet.</div>
      ) : (
        <div className="space-y-3">
          {data.threads.map(t => (
            <Link
              key={t.id}
              to={`/threads/${t.id}`}
              className="card block hover:border-gold/40 transition-colors group"
            >
              <div className="flex items-start justify-between gap-3">
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2 mb-1">
                    <span className="tag">{t.category}</span>
                    <span className="text-xs text-navy/40 dark:text-cream/40">
                      Wolf-{t.wolf_number} · {timeAgo(t.created_at)}
                    </span>
                  </div>
                  <h2 className="font-semibold text-base group-hover:text-gold truncate">
                    {t.title}
                  </h2>
                </div>
                <div className="flex items-center gap-3 text-xs text-navy/50 dark:text-cream/50 shrink-0 mt-1">
                  <span>▲ {t.upvotes}</span>
                  <span>💬 {t.reply_count}</span>
                </div>
              </div>
            </Link>
          ))}
        </div>
      )}

      {/* Pagination */}
      {data && data.totalPages > 1 && (
        <div className="flex items-center justify-center gap-4 pt-2">
          <button
            className="btn-ghost text-sm px-3 py-1"
            disabled={page === 1}
            onClick={() => setPage(p => p - 1)}
          >
            ← Prev
          </button>
          <span className="text-sm text-navy/60 dark:text-cream/60">
            Page {page} of {data.totalPages}
          </span>
          <button
            className="btn-ghost text-sm px-3 py-1"
            disabled={page === data.totalPages}
            onClick={() => setPage(p => p + 1)}
          >
            Next →
          </button>
        </div>
      )}
    </div>
  );
}
