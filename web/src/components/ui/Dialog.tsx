import { useEffect, useRef, type ReactNode } from 'react'
import { CloseIcon } from './icons'

interface DialogProps {
  open: boolean
  title: string
  onClose: () => void
  children: ReactNode
  /** "drawer": no desktop vira uma gaveta à direita, da altura da tela (no celular continua folha inferior). */
  variant?: 'modal' | 'drawer'
  /** Rodapé fixo (botões de salvar), fora da área que rola. */
  footer?: ReactNode
}

/**
 * Modal acessível com <dialog> nativo: foco preso, Esc fecha.
 * No celular abre como folha inferior; o conteúdo rola por dentro (cabeçalho fixo), inclusive com o teclado aberto.
 */
export function Dialog({ open, title, onClose, children, variant = 'modal', footer }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null)
  // Só fecha se o clique começou E terminou no fundo escuro: selecionar um texto e soltar o mouse fora não fecha.
  const pressedOnBackdrop = useRef(false)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  // Evita que a página de trás role junto enquanto o modal está aberto.
  useEffect(() => {
    if (!open) return
    const previous = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => {
      document.body.style.overflow = previous
    }
  }, [open])

  return (
    <dialog
      ref={ref}
      onClose={onClose}
      onPointerDown={(e) => {
        pressedOnBackdrop.current = e.target === ref.current
      }}
      onClick={(e) => {
        if (pressedOnBackdrop.current && e.target === ref.current) onClose()
        pressedOnBackdrop.current = false
      }}
      className={`m-0 mt-auto max-h-[92dvh] w-full max-w-none flex-col overflow-hidden rounded-t-2xl bg-white p-0 text-slate-900 shadow-xl backdrop:bg-slate-900/40 open:flex ${
        variant === 'drawer' ? 'sm:mt-0 sm:ml-auto sm:h-dvh sm:max-h-dvh sm:max-w-lg sm:rounded-none' : 'sm:m-auto sm:max-h-[85dvh] sm:max-w-lg sm:rounded-2xl'
      }`}
    >
      <div className="flex shrink-0 items-center justify-between border-b border-slate-100 px-5 py-3">
        <h2 className="truncate text-base font-semibold">{title}</h2>
        <button
          onClick={onClose}
          aria-label="Fechar"
          className="-mr-2 flex min-h-11 min-w-11 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900"
        >
          <CloseIcon />
        </button>
      </div>
      <div className={`min-h-0 flex-1 overflow-y-auto overscroll-contain px-5 pt-4 ${footer ? 'pb-4' : 'pb-[max(1rem,env(safe-area-inset-bottom))]'}`}>{open && children}</div>
      {footer && open && <div className="flex shrink-0 gap-2 border-t border-slate-100 bg-white px-5 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))]">{footer}</div>}
    </dialog>
  )
}
