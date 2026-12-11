import { useEffect, useRef, useState } from 'react'

const reducedMotion = () => typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches

/** Número que corre até o valor novo (de 0 na primeira vez). Sem animação para quem pede menos movimento. */
export function useCountUp(value: number, duration = 700) {
  const [shown, setShown] = useState(() => (reducedMotion() ? value : 0))
  const from = useRef(shown)

  useEffect(() => {
    if (reducedMotion()) return
    const start = from.current
    const began = performance.now()
    let frame = 0
    const step = (now: number) => {
      const t = Math.min(1, (now - began) / duration)
      // ease-out expo: rápido no começo, assenta devagar no valor.
      const eased = t === 1 ? 1 : 1 - 2 ** (-10 * t)
      const current = start + (value - start) * eased
      from.current = current
      setShown(t === 1 ? value : current)
      if (t < 1) frame = requestAnimationFrame(step)
    }
    frame = requestAnimationFrame(step)
    return () => cancelAnimationFrame(frame)
  }, [value, duration])

  // Com menos movimento pedido, mostra direto o valor (sem passar pelo efeito).
  return reducedMotion() ? value : shown
}
