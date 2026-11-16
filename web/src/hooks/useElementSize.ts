import { useCallback, useRef, useState } from 'react'

/**
 * Tamanho atual de um elemento, atualizado quando ele cresce ou encolhe (ex.: girar o celular).
 * Usado nos gráficos no lugar do ResponsiveContainer do Recharts, que não acompanhava a tela diminuindo
 * e deixava a página mais larga que o celular. Devolve um "callback ref": funciona mesmo se o elemento
 * só aparecer depois (ex.: alternar entre tabela e gráfico).
 */
export function useElementSize<T extends HTMLElement>() {
  const observer = useRef<ResizeObserver | null>(null)
  const [size, setSize] = useState({ width: 0, height: 0 })

  const ref = useCallback((element: T | null) => {
    observer.current?.disconnect()
    observer.current = null
    if (!element) return
    observer.current = new ResizeObserver(([entry]) =>
      setSize({ width: Math.floor(entry.contentRect.width), height: Math.floor(entry.contentRect.height) }),
    )
    observer.current.observe(element)
  }, [])

  return [ref, size] as const
}
