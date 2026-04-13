import { useState, useEffect } from 'react';
import { api } from '../hooks/useApi';

/**
 * Fetches a pre-signed URL for a media item and renders it inline (image)
 * or as a download link (PDF).
 */
export default function MediaAttachment({ mediaId, mediaType }) {
  const [url, setUrl] = useState(null);

  useEffect(() => {
    api(`/api/media/${mediaId}/url`)
      .then(r => r.json())
      .then(d => setUrl(d.url))
      .catch(() => {});
  }, [mediaId]);

  if (!url) return null;

  if (mediaType === 'image') {
    return (
      <a href={url} target="_blank" rel="noopener noreferrer">
        <img
          src={url}
          alt=""
          className="mt-3 max-h-80 rounded border border-navy/10 dark:border-cream/10 object-contain"
        />
      </a>
    );
  }

  return (
    <a
      href={url}
      target="_blank"
      rel="noopener noreferrer"
      className="inline-flex items-center gap-1 text-sm text-gold mt-2 hover:underline"
    >
      📄 Download PDF
    </a>
  );
}
