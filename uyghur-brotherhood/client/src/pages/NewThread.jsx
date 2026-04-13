import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api } from '../hooks/useApi';

const CATEGORIES = ['Culture', 'News', 'Family', 'Diaspora', 'Support', 'Language'];

export default function NewThread() {
  const navigate = useNavigate();
  const [form, setForm] = useState({ category: 'Culture', title: '', body: '' });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handle = e => setForm(f => ({ ...f, [e.target.name]: e.target.value }));

  const submit = async e => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const res = await api('/api/threads', {
        method: 'POST',
        body: JSON.stringify(form),
      });
      const data = await res.json();
      if (!res.ok) throw new Error(data.error || 'Failed to post thread');
      navigate(`/threads/${data.id}`);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="max-w-2xl mx-auto space-y-5">
      <h1 className="text-2xl font-bold">New Thread</h1>

      <form onSubmit={submit} className="card space-y-4">
        {error && <p className="text-red-500 text-sm">{error}</p>}

        <div>
          <label className="block text-sm font-medium mb-1">Category</label>
          <select name="category" className="input" value={form.category} onChange={handle}>
            {CATEGORIES.map(c => <option key={c}>{c}</option>)}
          </select>
        </div>

        <div>
          <label className="block text-sm font-medium mb-1">Title</label>
          <input
            name="title"
            type="text"
            required
            maxLength={300}
            className="input"
            placeholder="Thread title"
            value={form.title}
            onChange={handle}
          />
        </div>

        <div>
          <label className="block text-sm font-medium mb-1">Body</label>
          <textarea
            name="body"
            required
            className="input h-40 resize-y"
            placeholder="Write your post…"
            value={form.body}
            onChange={handle}
          />
        </div>

        <div className="flex gap-3">
          <button type="submit" className="btn-primary" disabled={loading}>
            {loading ? 'Posting…' : 'Post Thread'}
          </button>
          <button type="button" className="btn-ghost" onClick={() => navigate('/threads')}>
            Cancel
          </button>
        </div>
      </form>
    </div>
  );
}
