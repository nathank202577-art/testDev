import { Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { useTheme } from '../context/ThemeContext';
import { Navigate } from 'react-router-dom';

export default function Landing() {
  const { user, loading } = useAuth();
  const { dark, toggle } = useTheme();

  if (!loading && user) return <Navigate to="/threads" replace />;

  return (
    <div className="min-h-screen bg-navy text-cream flex flex-col">
      <header className="p-4 flex justify-end">
        <button onClick={toggle} className="p-2 rounded hover:bg-white/10 text-sm">
          {dark ? '☀️' : '🌙'}
        </button>
      </header>

      <main className="flex-1 flex items-center justify-center px-6">
        <div className="max-w-lg w-full text-center space-y-8">
          <div>
            <div className="text-6xl mb-4">🐺</div>
            <h1 className="text-4xl font-bold text-gold mb-2">Uyghur Brotherhood</h1>
            <p className="text-cream/70 text-lg">
              A private, invite-only community for Uyghur men.
            </p>
          </div>

          <div className="card bg-white/5 border-white/10 text-left space-y-3">
            <p className="text-cream/80 text-sm leading-relaxed">
              This platform is exclusively accessible via invitation. If you have received an invite
              code from an existing member, you may register below.
            </p>
            <p className="text-cream/60 text-xs">
              No real names. No avatars. Every member is known only by their Wolf number.
            </p>
          </div>

          <div className="flex flex-col sm:flex-row gap-3 justify-center">
            <Link to="/login" className="btn-primary px-8 py-2.5 text-base">
              Log In
            </Link>
            <Link to="/signup" className="btn-ghost border-cream/30 text-cream hover:bg-white/10 px-8 py-2.5 text-base">
              Register with Invite
            </Link>
          </div>
        </div>
      </main>
    </div>
  );
}
