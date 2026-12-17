import { useRef, type PointerEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { shiftMonth } from '@/lib/format'
import { haptic, prefersReducedMotion } from '@/lib/motion'

/** Quanto arrastar (px) ou com que velocidade (px/ms) para trocar de mês ao soltar. */
const TRIGGER_DISTANCE = 72
const TRIGGER_SPEED = 0.45
/** A página acompanha o dedo com resistência, até este deslocamento. */
const MAX_FOLLOW = 56
/** Perto das bordas fica o "voltar" do próprio sistema (iPhone): ali o gesto é dele. */
const EDGE = 24

/** Onde o gesto não troca de mês: linhas que deslizam para pagar, listas que rolam de lado, campos e modais. */
const IGNORE = '[data-swipe-row], [data-no-month-swipe], .overflow-x-auto, input, textarea, select, dialog'

/** Estado de navegação que diz de que lado o mês novo entra (1 = vem da direita, -1 = da esquerda). */
export type MonthNavState = { dir?: 1 | -1 } | null

/**
 * Deslizar para os lados na tela do mês (só no toque): para a esquerda vai ao mês seguinte, para a direita ao anterior.
 * A página segue o dedo de leve; soltar antes do limite volta para o lugar.
 */
export function useMonthSwipe(year: number, month: number) {
  const navigate = useNavigate()
  const ref = useRef<HTMLDivElement>(null)
  const start = useRef<{ x: number; y: number; time: number; horizontal: boolean | null } | null>(null)
  const dx = useRef(0)

  function place(x: number, animated: boolean) {
    const el = ref.current
    if (!el) return
    el.style.transition = animated ? 'translate 300ms var(--ease-out-expo)' : 'none'
    el.style.translate = x ? `${x}px 0` : ''
  }

  function go(dir: 1 | -1) {
    const target = shiftMonth(year, month, dir)
    haptic(8)
    navigate(`/mes/${target.year}/${target.month}`, { state: { dir } satisfies MonthNavState })
  }

  const handlers = {
    onPointerDown(e: PointerEvent<HTMLDivElement>) {
      if (e.pointerType !== 'touch') return
      if (e.clientX < EDGE || e.clientX > window.innerWidth - EDGE) return
      if ((e.target as HTMLElement).closest(IGNORE)) return
      start.current = { x: e.clientX, y: e.clientY, time: e.timeStamp, horizontal: null }
      dx.current = 0
    },
    onPointerMove(e: PointerEvent<HTMLDivElement>) {
      const s = start.current
      if (!s) return
      const x = e.clientX - s.x
      const y = e.clientY - s.y
      if (s.horizontal === null) {
        if (Math.abs(x) < 10 && Math.abs(y) < 10) return
        s.horizontal = Math.abs(x) > Math.abs(y) * 1.4
        if (!s.horizontal) {
          start.current = null
          return
        }
      }
      dx.current = x
      if (!prefersReducedMotion()) place(Math.sign(x) * Math.min(MAX_FOLLOW, Math.abs(x) * 0.35), false)
    },
    onPointerUp(e: PointerEvent<HTMLDivElement>) {
      const s = start.current
      start.current = null
      if (!s?.horizontal) return
      const speed = Math.abs(dx.current) / Math.max(1, e.timeStamp - s.time)
      if (Math.abs(dx.current) > TRIGGER_DISTANCE || (speed > TRIGGER_SPEED && Math.abs(dx.current) > 24)) {
        place(0, false)
        go(dx.current < 0 ? 1 : -1)
      } else place(0, true)
    },
    onPointerCancel() {
      start.current = null
      place(0, true)
    },
  }

  // Props para o elemento da página: <div {...useMonthSwipe(...)}>.
  return { ref, ...handlers }
}
