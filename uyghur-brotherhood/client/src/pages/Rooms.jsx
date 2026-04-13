import { useState, useEffect } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { api } from '../hooks/useApi';

export default function Rooms() {
  const navigate = useNavigate();
  const [rooms, setRooms] = useState([]);
  const [newName, setNewName] = useState('');
  const [joinCode, setJoinCode] = useState('');
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    api('/api/rooms').then(r => r.json()).then(setRooms);
  }, []);

  const createRoom = async e => {
    e.preventDefault();
    setError('');
    setCreating(true);
    const res = await api('/api/rooms', {
      method: 'POST',
      body: JSON.stringify({ name: newName }),
    });
    const data = await res.json();
    setCreating(false);
    if (res.ok) {
      navigate(`/rooms/${data.id}?inviteCode=${data.inviteCode}`);
    } else {
      setError(data.error || 'Failed to create room');
    }
  };

  const joinPrivate = async e => {
    e.preventDefault();
    setError('');
    const res = await api(`/api/rooms/join/${joinCode.trim().toUpperCase()}`);
    const data = await res.json();
    if (res.ok) {
      navigate(`/rooms/${data.id}?inviteCode=${joinCode.trim().toUpperCase()}`);
    } else {
      setError(data.error || 'Invalid room code');
    }
  };

  return (
    <div className="space-y-6 max-w-2xl">
      <h1 className="text-2xl font-bold">Chat Rooms</h1>

      {/* Public rooms */}
      <div>
        <h2 className="text-sm font-semibold uppercase tracking-wider text-navy/50 dark:text-cream/50 mb-3">
          Public Rooms
        </h2>
        <div className="space-y-2">
          {rooms.map(r => (
            <Link
              key={r.id}
              to={`/rooms/${r.id}`}
              className="card flex items-center justify-between hover:border-gold/40 transition-colors group"
            >
              <span className="font-medium group-hover:text-gold">🐺 {r.name}</span>
              <span className="text-xs text-navy/40 dark:text-cream/40">→</span>
            </Link>
          ))}
        </div>
      </div>

      {/* Create private room */}
      <div className="card space-y-3">
        <h2 className="font-semibold text-sm">Create Private Room</h2>
        {error && <p className="text-red-500 text-xs">{error}</p>}
        <form onSubmit={createRoom} className="flex gap-2">
          <input
            className="input flex-1"
            placeholder="Room name"
            value={newName}
            onChange={e => setNewName(e.target.value)}
            required
          />
          <button type="submit" className="btn-primary shrink-0" disabled={creating}>
            Create
          </button>
        </form>
      </div>

      {/* Join private room */}
      <div className="card space-y-3">
        <h2 className="font-semibold text-sm">Join Private Room</h2>
        <form onSubmit={joinPrivate} className="flex gap-2">
          <input
            className="input flex-1 font-mono uppercase tracking-widest"
            placeholder="Room invite code"
            value={joinCode}
            onChange={e => setJoinCode(e.target.value)}
            required
          />
          <button type="submit" className="btn-ghost shrink-0">Join</button>
        </form>
      </div>
    </div>
  );
}
