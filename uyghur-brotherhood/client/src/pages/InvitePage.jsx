import { useState, useEffect } from 'react';
import { api } from '../hooks/useApi';
import { useAuth } from '../context/AuthContext';

export default function InvitePage() {
  const { user } = useAuth();
  const [invite, setInvite] = useState(null);
  const [loading, setLoading] = useState(true);
  const [generating, setGenerating] = useState(false);
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');

  const fetchInvite = () => {
    setLoading(true);
    api('/api/invite/mine')
      .then(r => r.json())
      .then(d => { setInvite(d); setLoading(false); })
      .catch(() => setLoading(false));
  };

  useEffect(fetchInvite, []);

  const generate = async () => {
    setError('');
    setGenerating(true);
    const res = await api('/api/invite/generate', { method: 'POST' });
    const data = await res.json();
    setGenerating(false);
    if (res.ok) {
      setInvite(data);
    } else {
      setError(data.error || 'Failed to generate invite code');
    }
  };

  const copy = async () => {
    await navigator.clipboard.writeText(invite.code);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const daysLeft = invite
    ? Math.max(0, Math.ceil((new Date(invite.expiresAt) - Date.now()) / 86400000))
    : 0;

  return (
    <div className="max-w-md mx-auto space-y-6">
      <h1 className="text-2xl font-bold">Your Invite Code</h1>

      {!user?.canInvite && (
        <div className="card bg-gold/10 border-gold/30 text-sm space-y-1">
          <p className="font-semibold text-gold">Not yet eligible</p>
          <p className="text-navy/70 dark:text-cream/70">
            Your account must be at least 30 days old to generate invite codes.
            Eligibility is granted automatically.
          </p>
        </div>
      )}

      {user?.canInvite && (
        <div className="card space-y-4">
          {loading ? (
            <p className="text-sm text-navy/40 dark:text-cream/40">Loading…</p>
          ) : invite ? (
            <>
              <div>
                <p className="text-xs text-navy/50 dark:text-cream/50 mb-2">
                  Active code — expires in {daysLeft} day{daysLeft !== 1 ? 's' : ''}
                </p>
                <div className="flex items-center gap-2">
                  <code className="flex-1 bg-navy/5 dark:bg-cream/5 rounded px-4 py-2 font-mono text-lg tracking-widest text-gold border border-gold/20">
                    {invite.code}
                  </code>
                  <button onClick={copy} className="btn-primary px-4">
                    {copied ? '✓ Copied' : 'Copy'}
                  </button>
                </div>
              </div>
              <p className="text-xs text-navy/50 dark:text-cream/50">
                Share this code privately. It can only be used once. Generating a new code revokes this one.
              </p>
              <button onClick={generate} className="btn-ghost text-sm" disabled={generating}>
                Generate New Code
              </button>
            </>
          ) : (
            <>
              <p className="text-sm text-navy/60 dark:text-cream/60">
                You don't have an active invite code. Generate one to invite someone.
              </p>
              {error && <p className="text-red-500 text-sm">{error}</p>}
              <button onClick={generate} className="btn-primary" disabled={generating}>
                {generating ? 'Generating…' : 'Generate Invite Code'}
              </button>
            </>
          )}
        </div>
      )}

      <div className="card text-sm space-y-2 text-navy/60 dark:text-cream/60">
        <p className="font-semibold text-navy dark:text-cream">Rules</p>
        <ul className="list-disc list-inside space-y-1">
          <li>You may have one active invite code at a time.</li>
          <li>Codes expire after 7 days if unused.</li>
          <li>Each code can only be used once.</li>
          <li>If your account is banned, all your codes are immediately revoked.</li>
          <li>You are responsible for who you invite.</li>
        </ul>
      </div>
    </div>
  );
}
