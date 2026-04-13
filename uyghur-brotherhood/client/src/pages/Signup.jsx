import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export default function Signup() {
  const { signup } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [form, setForm] = useState({
    inviteCode: params.get('code') || '',
    email: '',
    password: '',
    confirm: '',
  });
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const handle = e => setForm(f => ({ ...f, [e.target.name]: e.target.value }));

  const submit = async e => {
    e.preventDefault();
    setError('');
    if (form.password !== form.confirm) {
      setError('Passwords do not match.');
      return;
    }
    if (form.password.length < 8) {
      setError('Password must be at least 8 characters.');
      return;
    }
    setLoading(true);
    try {
      const data = await signup(form.inviteCode.trim().toUpperCase(), form.email, form.password);
      navigate('/threads');
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-navy text-cream flex items-center justify-center px-4">
      <div className="w-full max-w-sm space-y-6">
        <div className="text-center">
          <div className="text-4xl mb-3">🐺</div>
          <h1 className="text-2xl font-bold text-gold">Join the Brotherhood</h1>
          <p className="text-cream/60 text-sm mt-1">Invite code required</p>
        </div>

        <form onSubmit={submit} className="card bg-white/5 border-white/10 space-y-4">
          {error && (
            <p className="text-red-400 text-sm bg-red-400/10 rounded p-2">{error}</p>
          )}
          <div>
            <label className="block text-sm mb-1 text-cream/80">Invite Code</label>
            <input
              name="inviteCode"
              type="text"
              required
              placeholder="e.g. A3F2B1C9E5D7"
              className="input bg-white/10 border-white/20 text-cream placeholder:text-cream/30 font-mono uppercase tracking-widest"
              value={form.inviteCode}
              onChange={handle}
            />
          </div>
          <div>
            <label className="block text-sm mb-1 text-cream/80">Email</label>
            <input
              name="email"
              type="email"
              required
              autoComplete="email"
              className="input bg-white/10 border-white/20 text-cream"
              value={form.email}
              onChange={handle}
            />
          </div>
          <div>
            <label className="block text-sm mb-1 text-cream/80">Password</label>
            <input
              name="password"
              type="password"
              required
              autoComplete="new-password"
              className="input bg-white/10 border-white/20 text-cream"
              value={form.password}
              onChange={handle}
            />
          </div>
          <div>
            <label className="block text-sm mb-1 text-cream/80">Confirm Password</label>
            <input
              name="confirm"
              type="password"
              required
              autoComplete="new-password"
              className="input bg-white/10 border-white/20 text-cream"
              value={form.confirm}
              onChange={handle}
            />
          </div>
          <button type="submit" className="btn-primary w-full py-2" disabled={loading}>
            {loading ? 'Creating account…' : 'Create Account'}
          </button>
        </form>

        <p className="text-center text-sm text-cream/50">
          Already have an account?{' '}
          <Link to="/login" className="text-gold">Log in</Link>
        </p>
        <p className="text-center">
          <Link to="/" className="text-cream/40 text-xs hover:text-cream/70">← Back</Link>
        </p>
      </div>
    </div>
  );
}
