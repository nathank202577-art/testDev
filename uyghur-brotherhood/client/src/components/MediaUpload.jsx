import { useState, useRef } from 'react';
import { api } from '../hooks/useApi';

/**
 * File-picker + upload component.
 * Props:
 *   linkedToType: 'thread' | 'reply' | 'message'
 *   linkedToId: UUID of the linked entity
 *   onUploaded: (mediaId, mediaType) => void
 */
export default function MediaUpload({ linkedToType, linkedToId, onUploaded }) {
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState('');
  const inputRef = useRef();

  const handleFile = async e => {
    const file = e.target.files[0];
    if (!file) return;
    setError('');
    setUploading(true);

    const fd = new FormData();
    fd.append('file', file);
    fd.append('linkedToType', linkedToType);
    fd.append('linkedToId', linkedToId);

    try {
      const res = await api('/api/media/upload', { method: 'POST', body: fd });
      const data = await res.json();
      if (!res.ok) throw new Error(data.error || 'Upload failed');
      onUploaded?.(data.mediaId, data.mediaType);
    } catch (err) {
      setError(err.message);
    } finally {
      setUploading(false);
      if (inputRef.current) inputRef.current.value = '';
    }
  };

  return (
    <div className="flex items-center gap-2">
      <input
        ref={inputRef}
        type="file"
        accept="image/jpeg,image/png,image/webp,application/pdf"
        className="hidden"
        onChange={handleFile}
      />
      <button
        type="button"
        onClick={() => inputRef.current?.click()}
        className="btn-ghost text-xs px-2 py-1"
        disabled={uploading}
      >
        {uploading ? '⏳ Uploading…' : '📎 Attach'}
      </button>
      {error && <span className="text-red-500 text-xs">{error}</span>}
    </div>
  );
}
