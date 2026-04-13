import { useState, useEffect, useRef } from 'react';
import { useParams, useSearchParams } from 'react-router-dom';
import { io } from 'socket.io-client';
import { useAuth } from '../context/AuthContext';
import { api } from '../hooks/useApi';
import ReportModal from '../components/ReportModal';

function timeStr(iso) {
  return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export default function RoomView() {
  const { id: roomId } = useParams();
  const [searchParams] = useSearchParams();
  const inviteCode = searchParams.get('inviteCode') || undefined;
  const { user } = useAuth();

  const [room, setRoom] = useState(null);
  const [messages, setMessages] = useState([]);
  const [onlineCount, setOnlineCount] = useState(0);
  const [input, setInput] = useState('');
  const [sendError, setSendError] = useState('');
  const [reporting, setReporting] = useState(null); // messageId
  const socketRef = useRef(null);
  const bottomRef = useRef(null);

  useEffect(() => {
    api(`/api/rooms/${roomId}`).then(r => r.json()).then(setRoom);
  }, [roomId]);

  // Socket connection
  useEffect(() => {
    const socket = io('/', {
      withCredentials: true,
      auth: {}, // token comes from cookie
    });
    socketRef.current = socket;

    socket.emit('join:room', { roomId, inviteCode }, (resp) => {
      if (resp?.ok) {
        setMessages(resp.messages.map(m => ({
          id: m.id,
          wolfNumber: m.wolf_number,
          body: m.body,
          createdAt: m.created_at,
        })));
      }
    });

    socket.on('message:new', (msg) => {
      setMessages(prev => [...prev, {
        id: msg.id,
        wolfNumber: msg.wolfNumber,
        body: msg.body,
        createdAt: msg.createdAt,
      }]);
    });

    socket.on('presence:update', ({ count }) => {
      setOnlineCount(count);
    });

    return () => {
      socket.emit('leave:room', { roomId });
      socket.disconnect();
    };
  }, [roomId, inviteCode]);

  // Auto-scroll to bottom
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const send = e => {
    e.preventDefault();
    if (!input.trim()) return;
    setSendError('');
    socketRef.current?.emit('message:send', { roomId, body: input.trim() }, (resp) => {
      if (resp?.error) setSendError(resp.error);
    });
    setInput('');
  };

  return (
    <div className="flex flex-col h-[calc(100vh-8rem)] max-w-3xl mx-auto">
      {/* Room header */}
      <div className="flex items-center justify-between mb-3">
        <h1 className="text-xl font-bold">
          🐺 {room?.name || '…'}
        </h1>
        <span className="text-xs text-navy/50 dark:text-cream/50">
          {onlineCount} {onlineCount === 1 ? 'wolf' : 'wolves'} online
        </span>
      </div>

      {/* Messages */}
      <div className="flex-1 overflow-y-auto space-y-1 pr-1">
        {messages.map(m => (
          <div
            key={m.id}
            className={`flex gap-2 group ${
              m.wolfNumber === user?.wolfNumber ? 'flex-row-reverse' : ''
            }`}
          >
            <div
              className={`max-w-[75%] rounded-lg px-3 py-2 text-sm ${
                m.wolfNumber === user?.wolfNumber
                  ? 'bg-gold text-white'
                  : 'bg-white dark:bg-white/10 border border-navy/10 dark:border-cream/10'
              }`}
            >
              {m.wolfNumber !== user?.wolfNumber && (
                <p className="text-[10px] font-semibold text-gold mb-0.5">
                  Wolf-{m.wolfNumber}
                </p>
              )}
              <p className="whitespace-pre-wrap break-words">{m.body}</p>
              <p className={`text-[10px] mt-1 ${
                m.wolfNumber === user?.wolfNumber ? 'text-white/60' : 'text-navy/40 dark:text-cream/40'
              }`}>
                {timeStr(m.createdAt)}
              </p>
            </div>
            <button
              onClick={() => setReporting(m.id)}
              className="opacity-0 group-hover:opacity-100 text-navy/20 hover:text-red-400 text-xs self-center transition-opacity"
            >
              ⚑
            </button>
          </div>
        ))}
        <div ref={bottomRef} />
      </div>

      {/* Input */}
      <form onSubmit={send} className="mt-3 flex gap-2">
        {sendError && <p className="text-red-500 text-xs absolute -mt-5">{sendError}</p>}
        <input
          className="input flex-1"
          placeholder="Message…"
          value={input}
          onChange={e => setInput(e.target.value)}
          maxLength={4000}
        />
        <button type="submit" className="btn-primary px-5" disabled={!input.trim()}>
          Send
        </button>
      </form>

      {reporting && (
        <ReportModal
          contentType="message"
          contentId={reporting}
          onClose={() => setReporting(null)}
        />
      )}
    </div>
  );
}
