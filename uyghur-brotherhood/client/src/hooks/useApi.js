/**
 * Thin wrapper around fetch that includes credentials and auto-refreshes
 * the access token on 401.
 */
export async function api(path, options = {}) {
  const opts = {
    credentials: 'include',
    headers: { 'Content-Type': 'application/json', ...options.headers },
    ...options,
  };

  // Don't set Content-Type for FormData (multer needs multipart boundary)
  if (options.body instanceof FormData) {
    delete opts.headers['Content-Type'];
  }

  let res = await fetch(path, opts);

  if (res.status === 401) {
    // Attempt silent refresh
    const refresh = await fetch('/api/auth/refresh', {
      method: 'POST',
      credentials: 'include',
    });
    if (refresh.ok) {
      res = await fetch(path, opts);
    }
  }

  return res;
}
