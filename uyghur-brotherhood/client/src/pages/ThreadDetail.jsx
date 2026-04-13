import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { api } from '../hooks/useApi';
import { useAuth } from '../context/AuthContext';
import ReportModal from '../components/ReportModal';
import MediaAttachment from '../components/MediaAttachment';
import MediaUpload from '../components/MediaUpload';

function timeAgo(iso) {
  const secs = Math.floor((Date.now() - new Date(iso)) / 1000);
  if (secs < 60) return `${secs}s ago`;
  if (secs < 3600) return `${Math.floor(secs / 60)}m ago`;
  if (secs < 86400) return `${Math.floor(secs / 3600)}h ago`;
  return `${Math.floor(secs / 86400)}d ago`;
}

function ReplyBox({ threadId, parentReplyId = null, depth = 0, onPosted }) {
  const [body, setBody] = useState('');
  const [loading, setLoading] = useState(false);
  const [open, setOpen] = useState(depth === 0);

  if (!open) {
    return (
      <button className="text-xs text-gold hover:underline mt-1" onClick={() => setOpen(true)}>
        Reply
      </button>
    );
  }

  const submit = async e => {
    e.preventDefault();
    setLoading(true);
    const res = await api('/api/replies', {
      method: 'POST',
      body: JSON.stringify({ threadId, parentReplyId, body }),
    });
    const data = await res.json();
    setLoading(false);
    if (res.ok) {
      setBody('');
      setOpen(depth === 0);
      onPosted?.(data);
    }
  };

  return (
    <form onSubmit={submit} className="mt-2 space-y-1">
      <textarea
        className="input h-20 resize-none text-sm"
        required
        placeholder="Write a reply…"
        value={body}
        onChange={e => setBody(e.target.value)}
      />
      <div className="flex gap-2">
        <button type="submit" className="btn-primary text-xs px-3 py-1" disabled={loading}>
          {loading ? '…' : 'Reply'}
        </button>
        {depth > 0 && (
          <button type="button" className="btn-ghost text-xs px-2 py-1" onClick={() => setOpen(false)}>
            Cancel
          </button>
        )}
      </div>
    </form>
  );
}

function ReplyCard({ reply, threadId, depth, onDeleted, onPosted, allReplies }) {
  const { user } = useAuth();
  const [upvotes, setUpvotes] = useState(reply.upvotes);
  const [hasUpvoted, setHasUpvoted] = useState(reply.has_upvoted);
  const [reporting, setReporting] = useState(false);

  const upvote = async () => {
    if (hasUpvoted) return;
    const res = await api(`/api/replies/${reply.id}/upvote`, { method: 'POST' });
    const data = await res.json();
    setUpvotes(data.upvotes);
    setHasUpvoted(true);
  };

  const del = async () => {
    if (!confirm('Delete this reply?')) return;
    await api(`/api/replies/${reply.id}`, { method: 'DELETE' });
    onDeleted?.(reply.id);
  };

  const children = allReplies.filter(r => r.parent_reply_id === reply.id);

  return (
    <div className={`${depth === 1 ? 'ml-6 border-l-2 border-gold/20 pl-4' : ''}`}>
      <div className="card mb-2">
        <div className="flex items-center gap-2 text-xs text-navy/50 dark:text-cream/50 mb-1">
          <span className="font-semibold text-navy dark:text-cream">Wolf-{reply.wolf_number}</span>
          <span>·</span>
          <span>{timeAgo(reply.created_at)}</span>
        </div>
        <p className="text-sm whitespace-pre-wrap">{reply.body}</p>
        <div className="flex items-center gap-3 mt-2">
          <button
            onClick={upvote}
            className={`text-xs flex items-center gap-1 ${hasUpvoted ? 'text-gold' : 'hover:text-gold'}`}
          >
            ▲ {upvotes}
          </button>
          {depth === 0 && <ReplyBox threadId={threadId} parentReplyId={reply.id} depth={1} onPosted={onPosted} />}
          <button onClick={() => setReporting(true)} className="text-xs text-navy/30 hover:text-red-500">
            Report
          </button>
          {(reply.author_id === user?.id || user?.isModerator) && (
            <button onClick={del} className="text-xs text-red-500 hover:text-red-700">Delete</button>
          )}
        </div>
      </div>

      {children.map(child => (
        <ReplyCard
          key={child.id}
          reply={child}
          threadId={threadId}
          depth={1}
          onDeleted={onDeleted}
          onPosted={onPosted}
          allReplies={allReplies}
        />
      ))}

      {reporting && (
        <ReportModal contentType="reply" contentId={reply.id} onClose={() => setReporting(false)} />
      )}
    </div>
  );
}

export default function ThreadDetail() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [thread, setThread] = useState(null);
  const [replies, setReplies] = useState([]);
  const [media, setMedia] = useState([]);
  const [loading, setLoading] = useState(true);
  const [upvotes, setUpvotes] = useState(0);
  const [hasUpvoted, setHasUpvoted] = useState(false);
  const [reporting, setReporting] = useState(false);

  useEffect(() => {
    api(`/api/threads/${id}`)
      .then(r => r.json())
      .then(d => {
        setThread(d.thread);
        setReplies(d.replies);
        setMedia(d.media);
        setUpvotes(d.thread.upvotes);
        setHasUpvoted(d.thread.has_upvoted);
        setLoading(false);
      });
  }, [id]);

  const handleUpvote = async () => {
    if (hasUpvoted) return;
    const res = await api(`/api/threads/${id}/upvote`, { method: 'POST' });
    const data = await res.json();
    setUpvotes(data.upvotes);
    setHasUpvoted(true);
  };

  const handleDelete = async () => {
    if (!confirm('Delete this thread?')) return;
    await api(`/api/threads/${id}`, { method: 'DELETE' });
    navigate('/threads');
  };

  const addReply = reply => setReplies(r => [...r, reply]);
  const removeReply = rid => setReplies(r => r.filter(x => x.id !== rid));

  if (loading) return <div className="text-center py-10 text-navy/40">Loading…</div>;
  if (!thread) return <div className="text-center py-10 text-red-500">Thread not found.</div>;

  const topReplies = replies.filter(r => !r.parent_reply_id);

  return (
    <div className="max-w-3xl mx-auto space-y-5">
      {/* Thread header */}
      <div className="card space-y-3">
        <div className="flex items-center gap-2 flex-wrap">
          <span className="tag">{thread.category}</span>
          <span className="text-xs text-navy/50 dark:text-cream/50">
            Wolf-{thread.wolf_number} · {timeAgo(thread.created_at)}
          </span>
        </div>
        <h1 className="text-xl font-bold">{thread.title}</h1>
        <p className="text-sm whitespace-pre-wrap leading-relaxed">{thread.body}</p>

        {/* Media attachments */}
        {media.map(m => (
          <MediaAttachment key={m.id} mediaId={m.id} mediaType={m.media_type} />
        ))}

        <div className="flex items-center gap-4 mt-2 text-sm">
          <button
            onClick={handleUpvote}
            className={`flex items-center gap-1 ${hasUpvoted ? 'text-gold' : 'hover:text-gold'}`}
          >
            ▲ {upvotes}
          </button>
          <span className="text-navy/40 dark:text-cream/40">💬 {replies.length}</span>
          <button onClick={() => setReporting(true)} className="text-xs text-navy/30 hover:text-red-500">
            Report
          </button>
          {(thread.author_id === user?.id || user?.isModerator) && (
            <button onClick={handleDelete} className="text-xs text-red-500 hover:text-red-700">
              Delete Thread
            </button>
          )}
        </div>

        <MediaUpload linkedToType="thread" linkedToId={id} onUploaded={() => {}} />
      </div>

      {/* Reply box */}
      <div className="card">
        <h2 className="font-semibold mb-3 text-sm">Add a Reply</h2>
        <ReplyBox threadId={id} depth={0} onPosted={addReply} />
      </div>

      {/* Replies */}
      <div className="space-y-2">
        {topReplies.map(r => (
          <ReplyCard
            key={r.id}
            reply={r}
            threadId={id}
            depth={0}
            onDeleted={removeReply}
            onPosted={addReply}
            allReplies={replies}
          />
        ))}
      </div>

      {reporting && (
        <ReportModal contentType="thread" contentId={id} onClose={() => setReporting(false)} />
      )}
    </div>
  );
}
