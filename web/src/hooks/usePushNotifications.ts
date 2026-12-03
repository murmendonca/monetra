import { useCallback, useEffect, useState } from 'react'
import { pushService } from '@/services/pushService'

/**
 * unsupported: navegador sem Web Push (no iPhone, só funciona com o app instalado na tela de início);
 * unavailable: servidor sem chaves configuradas; denied: a pessoa bloqueou notificações para o site.
 */
export type PushState = 'loading' | 'unsupported' | 'unavailable' | 'denied' | 'off' | 'on'

const supported = () => typeof window !== 'undefined' && 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window

/** No iPhone o Web Push só existe com o app instalado (aberto pela tela de início). */
export const isIosBrowser = () => /iphone|ipad|ipod/i.test(navigator.userAgent) && !window.matchMedia('(display-mode: standalone)').matches

async function registration() {
  // Em produção o main.tsx já registrou; em desenvolvimento registra só quando a pessoa liga os avisos.
  return (await navigator.serviceWorker.getRegistration()) ?? (await navigator.serviceWorker.register('/sw.js'))
}

function toUint8(base64url: string) {
  const base64 = (base64url + '='.repeat((4 - (base64url.length % 4)) % 4)).replace(/-/g, '+').replace(/_/g, '/')
  return Uint8Array.from(atob(base64), (c) => c.charCodeAt(0))
}

function toInput(subscription: PushSubscription) {
  const json = subscription.toJSON()
  return { endpoint: subscription.endpoint, p256dh: json.keys?.p256dh ?? '', auth: json.keys?.auth ?? '' }
}

/**
 * Desliga os avisos neste aparelho (usado ao sair da conta). Cancela a inscrição no navegador mesmo se a API falhar:
 * nesse caso o servidor descobre no próximo envio (o endereço passa a responder "não existe") e apaga o registro.
 */
export async function disablePushOnThisDevice() {
  if (!supported()) return
  try {
    const reg = await navigator.serviceWorker.getRegistration()
    const subscription = await reg?.pushManager.getSubscription()
    if (!subscription) return
    await Promise.race([pushService.remove(subscription.endpoint).catch(() => {}), new Promise((resolve) => setTimeout(resolve, 3000))])
    await subscription.unsubscribe()
  } catch {
    // Sair da conta nunca pode travar por causa dos avisos.
  }
}

export function usePushNotifications() {
  const [state, setState] = useState<PushState>('loading')
  const [publicKey, setPublicKey] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    async function load() {
      if (!supported()) return setState('unsupported')
      try {
        const config = await pushService.config()
        if (cancelled) return
        setPublicKey(config.publicKey)
        if (!config.publicKey) return setState('unavailable')
        if (Notification.permission === 'denied') return setState('denied')
        const reg = await navigator.serviceWorker.getRegistration()
        const current = await reg?.pushManager.getSubscription()
        // Reenvia a inscrição: o navegador pode ter trocado as chaves desde a última vez.
        if (current) await pushService.save(toInput(current))
        if (!cancelled) setState(current ? 'on' : 'off')
      } catch {
        if (!cancelled) setState('unavailable')
      }
    }
    load()
    return () => {
      cancelled = true
    }
  }, [])

  const enable = useCallback(async () => {
    if (!publicKey) return
    setBusy(true)
    setError(null)
    try {
      const permission = await Notification.requestPermission()
      if (permission !== 'granted') {
        setState(permission === 'denied' ? 'denied' : 'off')
        return
      }
      const reg = await registration()
      await navigator.serviceWorker.ready
      const subscription = (await reg.pushManager.getSubscription()) ?? (await reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: toUint8(publicKey) }))
      await pushService.save(toInput(subscription))
      setState('on')
    } catch {
      setError('Não foi possível ligar os avisos neste aparelho. Tente de novo.')
    } finally {
      setBusy(false)
    }
  }, [publicKey])

  const disable = useCallback(async () => {
    setBusy(true)
    setError(null)
    try {
      const reg = await navigator.serviceWorker.getRegistration()
      const subscription = await reg?.pushManager.getSubscription()
      if (subscription) {
        await pushService.remove(subscription.endpoint)
        await subscription.unsubscribe()
      }
      setState('off')
    } catch {
      setError('Não foi possível desligar os avisos. Tente de novo.')
    } finally {
      setBusy(false)
    }
  }, [])

  return { state, busy, error, enable, disable }
}
