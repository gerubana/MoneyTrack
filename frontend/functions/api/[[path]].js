export async function onRequest({ request, env }) {
  if (!env.API_ORIGIN || !env.API_ORIGIN_KEY) return new Response('Service unavailable', { status: 503 });
  let origin;
  try { origin = new URL(env.API_ORIGIN); } catch { return new Response('Service unavailable', { status: 503 }); }
  if (origin.protocol !== 'https:' || origin.username || origin.password) return new Response('Service unavailable', { status: 503 });
  const incoming = new URL(request.url);
  const sandbox = /^\/api\/sandbox\/(?:session|categories(?:\/\d+)?|transactions(?:\/(?:\d+|summary))?)$/.test(incoming.pathname);
  const requestOrigin = request.headers.get('Origin');
  if (!['GET', 'HEAD', 'OPTIONS'].includes(request.method) && requestOrigin !== incoming.origin && !(sandbox && requestOrigin === null)) {
    return new Response('Forbidden', { status: 403 });
  }
  const destination = new URL(incoming.pathname + incoming.search, origin.origin);
  const headers = new Headers();
  for (const name of ['Authorization', 'Cookie', 'Content-Type', 'Accept', 'Accept-Language', 'X-MoneyTrack-CSRF']) {
    if (sandbox && name === 'Cookie') continue;
    const value = request.headers.get(name);
    if (value !== null) headers.set(name, value);
  }
  headers.set('X-MoneyTrack-Origin', env.API_ORIGIN_KEY);
  headers.set('X-MoneyTrack-Client-IP', request.headers.get('CF-Connecting-IP') || 'unknown');
  let result;
  try {
    result = await fetch(destination, {
      method: request.method, headers,
      body: ['GET', 'HEAD'].includes(request.method) ? undefined : request.body,
      redirect: 'manual', signal: AbortSignal.timeout(14000)
    });
  } catch {
    return new Response('Service unavailable', { status: 503, headers: { 'Cache-Control': 'no-store' } });
  }
  const response = new Response(result.body, result);
  response.headers.set('Cache-Control', 'no-store');
  return response;
}
