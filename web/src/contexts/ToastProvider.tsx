import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { ToastContext, type ToastOptions } from './toastContext'

interface Current extends ToastOptions {
  id: number
}

/**
 * Um aviso por vez, embaixo da tela (acima da barra do celular). Um aviso novo "confirma" o anterior:
 * o onExpire dele roda na hora. Ao sair da página os pendentes também são confirmados.
 */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [toast, setToast] = useState<Current | null>(null)
  const current = useRef<Current | null>(null)
  const timer = useRef<number | undefined>(undefined)
  const nextId = useRef(1)

  const finish = useCallback((run: boolean) => {
    window.clearTimeout(timer.current)
    const previous = current.current
    current.current = null
    setToast(null)
    if (run) previous?.onExpire?.()
  }, [])

  const show = useCallback(
    (options: ToastOptions) => {
      finish(true)
      const next = { ...options, id: nextId.current++ }
      current.current = next
      setToast(next)
      timer.current = window.setTimeout(() => finish(true), options.duration ?? 5000)
    },
    [finish],
  )

  useEffect(() => {
    const flush = () => finish(true)
    window.addEventListener('pagehide', flush)
    return () => {
      window.removeEventListener('pagehide', flush)
      flush()
    }
  }, [finish])

  return (
    <ToastContext.Provider value={show}>
      {children}
      <div
        aria-live="polite"
        className="pointer-events-none fixed inset-x-0 bottom-[calc(4.5rem+env(safe-area-inset-bottom,0px))] z-40 flex justify-center px-4 lg:bottom-6 lg:pl-64"
      >
        {toast && (
          <div
            key={toast.id}
            role="status"
            className="pointer-events-auto flex max-w-md min-w-0 items-center gap-3 rounded-xl bg-slate-900 py-2 pr-2 pl-4 text-sm text-white shadow-lg"
          >
            <span className="min-w-0 flex-1">{toast.message}</span>
            {toast.action && (
              <button
                onClick={() => {
                  const action = toast.action!
                  finish(false)
                  action.onClick()
                }}
                className="min-h-9 shrink-0 rounded-lg px-3 font-semibold text-brand-100 hover:bg-white/10"
              >
                {toast.action.label}
              </button>
            )}
          </div>
        )}
      </div>
    </ToastContext.Provider>
  )
}
