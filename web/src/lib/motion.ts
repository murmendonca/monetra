import { flushSync } from 'react-dom'

/** Quem pediu "reduzir movimento" no sistema não vê animações de entrada, saída nem de troca de tela. */
export function prefersReducedMotion() {
  return typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
}

/** Toque curto de vibração (só Android: o Safari do iPhone não deixa sites vibrarem). */
export function haptic(ms = 10) {
  if (prefersReducedMotion()) return
  try {
    navigator.vibrate?.(ms)
  } catch {
    // Alguns navegadores bloqueiam a vibração sem um toque recente: não faz falta.
  }
}

type ViewTransitionDocument = Document & { startViewTransition?: (update: () => void) => unknown }

/**
 * Troca de tela com transição suave (View Transitions). Sem suporte (iOS antigo) ou com "reduzir movimento",
 * só troca, sem animação. O flushSync faz o React desenhar a tela nova dentro da transição.
 */
export function withViewTransition(update: () => void) {
  const doc = document as ViewTransitionDocument
  if (!doc.startViewTransition || prefersReducedMotion()) return update()
  doc.startViewTransition(() => flushSync(update))
}

const collapseEasing = 'cubic-bezier(0.16, 1, 0.3, 1)'

/** Linha de lançamento na lista do mês (marcada com data-entry-id). */
export function entryRow(entryId: number) {
  return document.querySelector<HTMLElement>(`[data-entry-id="${entryId}"]`)
}

/**
 * Item saindo da lista: desliza um pouco para o lado, some e fecha o espaço, e os de baixo sobem junto.
 * Resolve quando acabou (na hora, sem o elemento ou com "reduzir movimento").
 */
export function collapseOut(el: HTMLElement | null): Promise<void> {
  if (!el || prefersReducedMotion() || !el.animate) return Promise.resolve()
  const height = el.offsetHeight
  const animation = el.animate(
    [
      { height: `${height}px`, opacity: 1, translate: '0 0' },
      { height: `${height}px`, opacity: 0, translate: '-24px 0', offset: 0.45 },
      { height: '0px', opacity: 0, translate: '-24px 0' },
    ],
    { duration: 380, easing: collapseEasing, fill: 'forwards' },
  )
  return animation.finished.then(
    () => undefined,
    () => undefined,
  )
}

/** O contrário de collapseOut: o item volta abrindo espaço (ex.: "Desfazer" de uma exclusão). */
export function expandIn(el: HTMLElement | null) {
  if (!el || prefersReducedMotion() || !el.animate) return
  const height = el.offsetHeight
  el.animate(
    [
      { height: '0px', opacity: 0 },
      { height: `${height}px`, opacity: 1 },
    ],
    { duration: 360, easing: collapseEasing },
  )
}
