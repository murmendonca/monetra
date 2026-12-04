import type { ReactNode } from 'react'

const banners = {
  success: 'bg-emerald-50 text-emerald-900 ring-emerald-200',
  warning: 'bg-amber-50 text-amber-900 ring-amber-200',
  danger: 'bg-red-50 text-red-900 ring-red-200',
}

const dots = { success: 'bg-emerald-500', warning: 'bg-amber-500', danger: 'bg-red-500', neutral: 'bg-slate-400' }

export type InsightTone = keyof typeof dots

/** O veredito do card em uma frase ("Tudo em dia", "1 conta atrasada"), com a explicação logo abaixo. */
export function StatusBanner({ tone, title, children }: { tone: keyof typeof banners; title: string; children: ReactNode }) {
  return (
    <div role="status" className={`rounded-lg px-3.5 py-3 ring-1 ${banners[tone]}`}>
      <p className="font-semibold">{title}</p>
      <p className="mt-0.5 text-sm opacity-90">{children}</p>
    </div>
  )
}

export interface Insight {
  key: string
  tone: InsightTone
  text: ReactNode
}

/** Leituras curtas em texto, no lugar de gráfico: uma bolinha de cor diz se é bom, atenção ou problema. */
/** `columns`: em duas colunas quando o card ocupa a largura toda (frases curtas numa linha longa ficam soltas). */
export function InsightList({ items, columns = false }: { items: Insight[]; columns?: boolean }) {
  if (items.length === 0) return null
  return (
    <ul className={columns ? 'grid gap-x-8 gap-y-2.5 md:grid-cols-2' : 'space-y-2.5'}>
      {items.map((item) => (
        <li key={item.key} className="flex gap-2.5 text-sm text-slate-700">
          <span aria-hidden className={`mt-1.5 size-2 shrink-0 rounded-full ${dots[item.tone]}`} />
          <span className="min-w-0">{item.text}</span>
        </li>
      ))}
    </ul>
  )
}

/** Linha "rótulo ............ valor", que não estoura a largura no celular como três números lado a lado. */
export function ValueRow({ label, value, hint, strong, tone }: { label: string; value: string; hint?: string; strong?: boolean; tone?: 'positive' | 'negative' }) {
  const color = tone === 'negative' ? 'text-red-700' : tone === 'positive' ? 'text-emerald-700' : 'text-slate-900'
  return (
    <div className="flex items-baseline justify-between gap-3 py-2">
      <dt className="min-w-0 text-sm text-slate-600">
        {label}
        {hint && <span className="block text-xs text-slate-400">{hint}</span>}
      </dt>
      <dd className={`shrink-0 tabular-nums ${strong ? 'text-lg font-bold' : 'text-sm font-semibold'} ${color}`}>{value}</dd>
    </div>
  )
}
