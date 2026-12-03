// Service worker mínimo: permite instalar o Monetra como app. Não guarda dados financeiros em cache;
// só a casca do site (HTML/JS/CSS) para abrir mais rápido, sempre buscando a versão nova primeiro.
const CACHE = 'monetra-shell-v2'

self.addEventListener('install', () => self.skipWaiting())

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys().then((keys) => Promise.all(keys.filter((k) => k !== CACHE).map((k) => caches.delete(k)))).then(() => self.clients.claim()),
  )
})

self.addEventListener('fetch', (event) => {
  const { request } = event
  const url = new URL(request.url)
  // Só a casca do próprio site; API, Supabase e outros domínios passam direto.
  if (request.method !== 'GET' || url.origin !== self.location.origin || url.pathname.startsWith('/api')) return

  event.respondWith(
    fetch(request)
      .then((response) => {
        if (response.ok) {
          const copy = response.clone()
          caches.open(CACHE).then((cache) => cache.put(request.mode === 'navigate' ? '/' : request, copy))
        }
        return response
      })
      .catch(() => caches.match(request.mode === 'navigate' ? '/' : request).then((cached) => cached ?? Response.error())),
  )
})

// Avisos de vencimento: a API manda { title, body, url, tag } uma vez por dia.
self.addEventListener('push', (event) => {
  const data = event.data ? event.data.json() : {}
  event.waitUntil(
    self.registration.showNotification(data.title || 'Monetra', {
      body: data.body || '',
      tag: data.tag || 'monetra',
      icon: '/icon-192.png',
      badge: '/icon-192.png',
      data: { url: data.url || '/mes' },
    }),
  )
})

// Tocar no aviso abre o mês (reaproveita a janela do Monetra se já estiver aberta).
self.addEventListener('notificationclick', (event) => {
  event.notification.close()
  const url = new URL(event.notification.data?.url || '/mes', self.location.origin).href
  event.waitUntil(
    self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then((windows) => {
      const open = windows.find((w) => new URL(w.url).origin === self.location.origin)
      if (open) return open.navigate(url).then((w) => (w ?? open).focus())
      return self.clients.openWindow(url)
    }),
  )
})
