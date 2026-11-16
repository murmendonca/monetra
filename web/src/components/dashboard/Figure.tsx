import type { ReactNode } from 'react'

const tones = { default: 'text-slate-900', positive: 'text-emerald-700', negative: 'text-red-700' }

/** Número de destaque dos cards da tela inicial: mesmo tamanho em todos, para as linhas baterem. */
export function Figure({ label, value, hint, tone = 'default' }: { label: string; value: ReactNode; hint?: string; tone?: keyof typeof tones }) {
  return (
    <div className="min-w-0">
      <dt className="truncate text-xs text-slate-500 sm:text-sm">{label}</dt>
      <dd className={`mt-0.5 whitespace-nowrap text-lg font-bold tracking-tight tabular-nums min-[360px]:text-xl ${tones[tone]}`}>{value}</dd>
      {hint && <dd className="text-xs text-slate-500">{hint}</dd>}
    </div>
  )
}
