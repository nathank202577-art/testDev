import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext';
import { ThemeProvider } from './context/ThemeContext';

import Layout from './components/Layout';
import Landing from './pages/Landing';
import Login from './pages/Login';
import Signup from './pages/Signup';
import Threads from './pages/Threads';
import NewThread from './pages/NewThread';
import ThreadDetail from './pages/ThreadDetail';
import Rooms from './pages/Rooms';
import RoomView from './pages/RoomView';
import InvitePage from './pages/InvitePage';
import AdminDashboard from './pages/AdminDashboard';

function RequireAuth({ children }) {
  const { user, loading } = useAuth();
  if (loading) return <div className="flex h-screen items-center justify-center text-gold text-2xl">🐺</div>;
  return user ? children : <Navigate to="/login" replace />;
}

function RequireMod({ children }) {
  const { user, loading } = useAuth();
  if (loading) return null;
  return user?.isModerator ? children : <Navigate to="/threads" replace />;
}

export default function App() {
  return (
    <ThemeProvider>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/" element={<Landing />} />
            <Route path="/login" element={<Login />} />
            <Route path="/signup" element={<Signup />} />

            <Route element={<RequireAuth><Layout /></RequireAuth>}>
              <Route path="/threads" element={<Threads />} />
              <Route path="/threads/new" element={<NewThread />} />
              <Route path="/threads/:id" element={<ThreadDetail />} />
              <Route path="/rooms" element={<Rooms />} />
              <Route path="/rooms/:id" element={<RoomView />} />
              <Route path="/invite" element={<InvitePage />} />
              <Route path="/admin" element={<RequireMod><AdminDashboard /></RequireMod>} />
            </Route>

            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </ThemeProvider>
  );
}
