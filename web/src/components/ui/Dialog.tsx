import { useEffect, useRef, useState, type PointerEvent, type ReactNode, type RefObject } from 'react'
import { prefersReducedMotion } from '@/lib/motion'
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

/** Quanto arrastar (px) ou com que velocidade (px/ms) a folha para baixo para ela fechar ao soltar. */
const DRAG_CLOSE_DISTANCE = 96
const DRAG_CLOSE_SPEED = 0.5
/** Tempo máximo da saída: se a animação não avisar que terminou, fecha assim mesmo. */
const EXIT_FALLBACK_MS = 400

/**
 * Modal acessível com <dialog> nativo: foco preso, Esc ou o X fecham. Clicar fora não fecha, para não perder o que foi digitado.
 * No celular abre como folha inferior que sobe deslizando; arrastar pela alça para baixo fecha. O conteúdo rola por dentro
 * (cabeçalho fixo), inclusive com o teclado aberto. Ao fechar, a folha desce (ou a gaveta sai pela direita) com o último
 * conteúdo ainda na tela, para não piscar.
 */
export function Dialog({ open, title, onClose, children, variant = 'modal', footer }: DialogProps) {
  const ref = useRef<HTMLDialogElement>(null)
  const openRef = useRef(open)
  useEffect(() => {
    openRef.current = open
  }, [open])

  // Saindo: a animação de saída roda com o que estava na tela, mesmo que quem chamou já tenha limpado o conteúdo.
  const [prevOpen, setPrevOpen] = useState(open)
  const [closing, setClosing] = useState(false)
  const [shown, setShown] = useState({ title, children, footer })
  if (open !== prevOpen) {
    setPrevOpen(open)
    setClosing(!open)
  }
  if (open && (shown.title !== title || shown.children !== children || shown.footer !== footer)) setShown({ title, children, footer })
  const content = open ? { title, children, footer } : shown

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open) {
      if (!dialog.open) dialog.showModal()
      return
    }
    if (!dialog.open) return setClosing(false)
    const finish = () => {
      dialog.close()
      dialog.style.removeProperty('transform')
      dialog.style.removeProperty('transition')
      dialog.style.removeProperty('--sheet-from')
      setClosing(false)
    }
    if (prefersReducedMotion()) return finish()
    const onEnd = (e: AnimationEvent) => e.target === dialog && finish()
    dialog.addEventListener('animationend', onEnd)
    const timer = window.setTimeout(finish, EXIT_FALLBACK_MS)
    return () => {
      dialog.removeEventListener('animationend', onEnd)
      window.clearTimeout(timer)
    }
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

  const drag = useSheetDrag(ref, onClose)

  return (
    <dialog
      ref={ref}
      data-state={open ? 'open' : 'closing'}
      // Esc: fecha pelo mesmo caminho do X, para a saída também ser animada.
      onCancel={(e) => {
        e.preventDefault()
        onClose()
      }}
      // No React o "close" sobe pela árvore: sem esse filtro, fechar um modal aberto de dentro de outro (ex.: fixo dentro da gaveta) fecha os dois.
      // Só avisa quando o navegador fechou por conta própria; quando fechamos depois da animação, quem chamou já sabe.
      onClose={(e) => e.target === e.currentTarget && openRef.current && onClose()}
      className={`sheet m-0 mt-auto max-h-[92dvh] w-full max-w-none flex-col overflow-hidden rounded-t-2xl bg-white p-0 text-slate-900 shadow-xl backdrop:bg-slate-900/40 open:flex ${
        variant === 'drawer'
          ? 'sheet-drawer sm:mt-0 sm:ml-auto sm:h-dvh sm:max-h-dvh sm:max-w-lg sm:rounded-none'
          : 'sheet-modal sm:m-auto sm:max-h-[85dvh] sm:max-w-lg sm:rounded-2xl'
      }`}
    >
      {/* Cabeçalho = alça: no celular, arrastar para baixo fecha a folha. */}
      <div {...drag} className="shrink-0 touch-none border-b border-slate-100 sm:touch-auto">
        <div aria-hidden="true" className="mx-auto mt-2 h-1 w-9 rounded-full bg-slate-300 sm:hidden" />
        <div className="flex items-center justify-between px-5 pt-1 pb-2 sm:py-3">
          <h2 className="truncate text-base font-semibold">{content.title}</h2>
          <button
            onClick={onClose}
            aria-label="Fechar"
            className="pressable -mr-2 flex min-h-11 min-w-11 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900"
          >
            <CloseIcon />
          </button>
        </div>
      </div>
      {/* flex-auto (e não flex-1): sem altura fixa no modal, o Safari do iPhone trata a base 0% como zero e espreme o conteúdo. */}
      <div className={`min-h-0 flex-auto overflow-y-auto overscroll-contain px-5 pt-4 ${content.footer ? 'pb-4' : 'pb-[max(1rem,env(safe-area-inset-bottom))]'}`}>
        {(open || closing) && content.children}
      </div>
      {content.footer && (open || closing) && (
        <div className="flex shrink-0 gap-2 border-t border-slate-100 bg-white px-5 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))]">{content.footer}</div>
      )}
    </dialog>
  )
}

/**
 * Arrastar a folha para baixo pelo cabeçalho (só no toque e só no celular, onde ela é folha inferior).
 * Passou do limite ou foi um puxão rápido: fecha, descendo a partir de onde o dedo largou. Senão, volta para o lugar.
 */
function useSheetDrag(ref: RefObject<HTMLDialogElement | null>, onClose: () => void) {
  const start = useRef<{ y: number; time: number; dragging: boolean } | null>(null)
  const offset = useRef(0)

  function place(y: number, animated: boolean) {
    const dialog = ref.current
    if (!dialog) return
    dialog.style.transition = animated ? 'transform 280ms var(--ease-out-expo)' : 'none'
    dialog.style.transform = y > 0 ? `translateY(${y}px)` : ''
  }

  return {
    onPointerDown(e: PointerEvent<HTMLDivElement>) {
      if (e.pointerType !== 'touch' || !window.matchMedia('(max-width: 639px)').matches) return
      if ((e.target as HTMLElement).closest('button')) return
      start.current = { y: e.clientY, time: e.timeStamp, dragging: false }
      offset.current = 0
    },
    onPointerMove(e: PointerEvent<HTMLDivElement>) {
      const s = start.current
      if (!s) return
      const dy = e.clientY - s.y
      if (!s.dragging) {
        if (Math.abs(dy) < 4) return
        s.dragging = true
        e.currentTarget.setPointerCapture(e.pointerId)
      }
      // Para cima, resiste (a folha já está no alto); para baixo, segue o dedo.
      offset.current = dy > 0 ? dy : 0
      place(offset.current, false)
    },
    onPointerUp(e: PointerEvent<HTMLDivElement>) {
      const s = start.current
      start.current = null
      if (!s?.dragging) return
      const speed = offset.current / Math.max(1, e.timeStamp - s.time)
      if (offset.current > DRAG_CLOSE_DISTANCE || speed > DRAG_CLOSE_SPEED) {
        ref.current?.style.setProperty('--sheet-from', `${offset.current}px`)
        onClose()
      } else place(0, true)
    },
    onPointerCancel() {
      start.current = null
      place(0, true)
    },
  }
}
