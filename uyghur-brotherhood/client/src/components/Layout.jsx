import { Outlet, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { useTheme } from '../context/ThemeContext';

export default function Layout() {
  const { user, logout } = useAuth();
  const { dark, toggle } = useTheme();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logout();
    navigate('/');
  };

  const navLinkClass = ({ isActive }) =>
    `text-sm font-medium px-3 py-1.5 rounded transition-colors ${
      isActive
        ? 'bg-gold text-white'
        : 'hover:text-gold'
    }`;

  return (
    <div className="min-h-screen flex flex-col">
      {/* ── Top nav ── */}
      <header className="bg-navy text-cream sticky top-0 z-50 border-b border-white/10">
        <div className="max-w-5xl mx-auto px-4 h-14 flex items-center justify-between gap-4">
          <NavLink to="/threads" className="flex items-center gap-2 font-bold text-lg text-gold">
            <span>🐺</span>
            <span className="hidden sm:inline">Uyghur Brotherhood</span>
          </NavLink>

          <nav className="flex items-center gap-1">
            <NavLink to="/threads" className={navLinkClass}>Threads</NavLink>
            <NavLink to="/rooms" className={navLinkClass}>Rooms</NavLink>
            <NavLink to="/invite" className={navLinkClass}>Invite</NavLink>
            {user?.isModerator && (
              <NavLink to="/admin" className={navLinkClass}>Admin</NavLink>
            )}
          </nav>

          <div className="flex items-center gap-2">
            <span className="text-xs text-cream/60 hidden sm:inline">
              Wolf-{user?.wolfNumber}
            </span>
            <button
              onClick={toggle}
              className="p-1.5 rounded hover:bg-white/10 text-sm"
              aria-label="Toggle dark mode"
            >
              {dark ? '☀️' : '🌙'}
            </button>
            <button onClick={handleLogout} className="btn-ghost text-xs px-2 py-1">
              Logout
            </button>
          </div>
        </div>
      </header>

      {/* ── Main content ── */}
      <main className="flex-1 max-w-5xl mx-auto w-full px-4 py-6">
        <Outlet />
      </main>
    </div>
  );
}
