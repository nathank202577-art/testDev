import { useState } from 'react';
import { api } from '../hooks/useApi';

export default function ReportModal({ contentType, contentId, onClose }) {
  const [reason, setReason] = useState('');
  const [loading, setLoading] = useState(false);
  const [done, setDone] = useState(false);

  const submit = async e => {
    e.preventDefault();
    setLoading(true);
    await api('/api/reports', {
      method: 'POST',
      body: JSON.stringify({ contentType, contentId, reason }),
    });
    setDone(true);
    setLoading(false);
  };

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 px-4">
      <div className="card w-full max-w-sm space-y-4">
        <h2 className="font-bold text-lg">Report Content</h2>
        {done ? (
          <>
            <p className="text-sm text-green-600 dark:text-green-400">Report submitted. Thank you.</p>
            <button className="btn-ghost w-full" onClick={onClose}>Close</button>
          </>
        ) : (
          <form onSubmit={submit} className="space-y-3">
            <textarea
              className="input h-24 resize-none"
              placeholder="Describe the issue…"
              required
              value={reason}
              onChange={e => setReason(e.target.value)}
            />
            <div className="flex gap-2">
              <button type="submit" className="btn-primary flex-1" disabled={loading}>
                {loading ? 'Sending…' : 'Submit Report'}
              </button>
              <button type="button" className="btn-ghost flex-1" onClick={onClose}>Cancel</button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
