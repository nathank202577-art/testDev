import { useState, useEffect } from 'react';
import { api } from '../hooks/useApi';
import { useAuth } from '../context/AuthContext';

function ReportsTab() {
  const [reports, setReports] = useState([]);
  const [showResolved, setShowResolved] = useState(false);

  const load = () => {
    api(`/api/admin/reports?resolved=${showResolved}`)
      .then(r => r.json())
      .then(setReports);
  };

  useEffect(load, [showResolved]);

  const resolve = async (id) => {
    await api(`/api/admin/reports/${id}/resolve`, { method: 'POST' });
    setReports(r => r.filter(x => x.id !== id));
  };

  const ban = async (wolf) => {
    // Need userId — fetch via wolf search
    const res = await api(`/api/admin/users?q=${wolf}`);
    const users = await res.json();
    const user = users.find(u => u.wolf_number === wolf);
    if (!user) return alert('User not found');
    if (!confirm(`Ban Wolf-${wolf}?`)) return;
    await api(`/api/admin/ban/${user.id}`, { method: 'POST' });
    alert(`Wolf-${wolf} banned.`);
    load();
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center gap-3">
        <h2 className="font-bold">Reports</h2>
        <button
          className={`text-xs px-2 py-1 rounded ${showResolved ? 'bg-gold text-white' : 'btn-ghost'}`}
          onClick={() => setShowResolved(s => !s)}
        >
          {showResolved ? 'Showing Resolved' : 'Show Resolved'}
        </button>
      </div>

      {!reports.length ? (
        <p className="text-sm text-navy/40 dark:text-cream/40">No reports.</p>
      ) : (
        <div className="space-y-2">
          {reports.map(r => (
            <div key={r.id} className="card space-y-2">
              <div className="flex items-center gap-2 flex-wrap">
                <span className="tag">{r.content_type}</span>
                <span className="text-xs text-navy/50 dark:text-cream/50">
                  Reported by Wolf-{r.reporter_wolf}
                </span>
              </div>
              <p className="text-sm">{r.reason}</p>
              <p className="text-xs text-navy/40 dark:text-cream/40 font-mono">
                Content ID: {r.content_id}
              </p>
              <div className="flex gap-2">
                {!r.is_resolved && (
                  <button className="btn-ghost text-xs px-2 py-1" onClick={() => resolve(r.id)}>
                    Resolve
                  </button>
                )}
                <button
                  className="btn-danger text-xs px-2 py-1"
                  onClick={() => ban(r.reporter_wolf)}
                >
                  Ban Reporter (Wolf-{r.reporter_wolf})
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

function UsersTab() {
  const { user: self } = useAuth();
  const [users, setUsers] = useState([]);
  const [q, setQ] = useState('');

  const load = () => {
    const params = q ? `?q=${q}` : '';
    api(`/api/admin/users${params}`).then(r => r.json()).then(setUsers);
  };

  useEffect(() => { load(); }, []);

  const ban = async (u) => {
    if (!confirm(`Ban Wolf-${u.wolf_number}?`)) return;
    await api(`/api/admin/ban/${u.id}`, { method: 'POST' });
    load();
  };

  const unban = async (u) => {
    await api(`/api/admin/unban/${u.id}`, { method: 'POST' });
    load();
  };

  const mod = async (u) => {
    await api(`/api/admin/mod/${u.id}`, { method: 'POST' });
    load();
  };

  const unmod = async (u) => {
    await api(`/api/admin/unmod/${u.id}`, { method: 'POST' });
    load();
  };

  return (
    <div className="space-y-4">
      <h2 className="font-bold">Users</h2>
      <div className="flex gap-2">
        <input
          className="input max-w-xs"
          placeholder="Search Wolf number…"
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && load()}
        />
        <button className="btn-ghost text-sm px-3" onClick={load}>Search</button>
      </div>
      <div className="space-y-2">
        {users.map(u => (
          <div key={u.id} className="card flex items-center justify-between gap-3 flex-wrap">
            <div className="text-sm">
              <span className="font-bold">Wolf-{u.wolf_number}</span>
              {u.is_moderator && <span className="tag ml-2">Mod</span>}
              {u.is_banned && <span className="ml-2 text-xs text-red-500 font-semibold">Banned</span>}
            </div>
            <div className="flex gap-2 flex-wrap">
              {!u.is_banned ? (
                <button className="btn-danger text-xs px-2 py-1" onClick={() => ban(u)}>Ban</button>
              ) : (
                <button className="btn-ghost text-xs px-2 py-1" onClick={() => unban(u)}>Unban</button>
              )}
              {self?.wolfNumber === 1 && (
                !u.is_moderator ? (
                  <button className="btn-ghost text-xs px-2 py-1" onClick={() => mod(u)}>Make Mod</button>
                ) : (
                  <button className="btn-ghost text-xs px-2 py-1" onClick={() => unmod(u)}>Remove Mod</button>
                )
              )}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

function BlocklistTab() {
  const [words, setWords] = useState([]);
  const [newWord, setNewWord] = useState('');

  const load = () => {
    api('/api/admin/blocklist').then(r => r.json()).then(setWords);
  };

  useEffect(load, []);

  const add = async e => {
    e.preventDefault();
    await api('/api/admin/blocklist', {
      method: 'POST',
      body: JSON.stringify({ word: newWord }),
    });
    setNewWord('');
    load();
  };

  const remove = async (id) => {
    await api(`/api/admin/blocklist/${id}`, { method: 'DELETE' });
    load();
  };

  return (
    <div className="space-y-4">
      <h2 className="font-bold">Word Blocklist</h2>
      <form onSubmit={add} className="flex gap-2">
        <input
          className="input max-w-xs"
          placeholder="Add blocked word…"
          value={newWord}
          onChange={e => setNewWord(e.target.value)}
          required
        />
        <button type="submit" className="btn-primary text-sm px-3">Add</button>
      </form>
      <div className="flex flex-wrap gap-2">
        {words.map(w => (
          <span key={w.id} className="inline-flex items-center gap-1 bg-red-100 dark:bg-red-900/30 text-red-700 dark:text-red-300 text-xs rounded px-2 py-1">
            {w.word}
            <button onClick={() => remove(w.id)} className="hover:text-red-900 ml-1">×</button>
          </span>
        ))}
        {!words.length && <p className="text-sm text-navy/40 dark:text-cream/40">No blocked words.</p>}
      </div>
    </div>
  );
}

export default function AdminDashboard() {
  const [tab, setTab] = useState('reports');

  const tabs = [
    { id: 'reports', label: 'Reports' },
    { id: 'users',   label: 'Users' },
    { id: 'blocklist', label: 'Blocklist' },
  ];

  return (
    <div className="space-y-5 max-w-3xl">
      <h1 className="text-2xl font-bold">Admin Dashboard</h1>

      <div className="flex gap-1 border-b border-navy/10 dark:border-cream/10">
        {tabs.map(t => (
          <button
            key={t.id}
            onClick={() => setTab(t.id)}
            className={`px-4 py-2 text-sm font-medium transition-colors border-b-2 -mb-px ${
              tab === t.id
                ? 'border-gold text-gold'
                : 'border-transparent hover:text-gold'
            }`}
          >
            {t.label}
          </button>
        ))}
      </div>

      <div>
        {tab === 'reports'   && <ReportsTab />}
        {tab === 'users'     && <UsersTab />}
        {tab === 'blocklist' && <BlocklistTab />}
      </div>
    </div>
  );
}
