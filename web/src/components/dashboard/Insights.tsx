/** Linha "rótulo ............ valor", com um quadradinho de cor opcional (a legenda de uma barra ao lado). */
export function ValueRow({ label, value, swatch, strong, tone }: { label: string; value: string; swatch?: string; strong?: boolean; tone?: 'negative' }) {
  return (
    <div className="flex items-baseline justify-between gap-3 py-2">
      <dt className="flex min-w-0 items-center gap-2 text-sm text-slate-600">
        {swatch && <span aria-hidden="true" className={`size-2.5 shrink-0 rounded-sm ${swatch}`} />}
        <span className="truncate">{label}</span>
      </dt>
      <dd className={`shrink-0 tabular-nums ${strong ? 'text-base font-semibold' : 'text-sm font-semibold'} ${tone === 'negative' ? 'text-red-700' : 'text-slate-900'}`}>
        {value}
      </dd>
    </div>
  )
}

/** Mini indicador numa grade: rótulo curto em cima, valor embaixo. */
export function MiniStat({ label, value, tone }: { label: string; value: string; tone?: 'good' | 'bad' | 'warn' }) {
  const color = tone === 'good' ? 'text-brand-700' : tone === 'bad' ? 'text-red-700' : tone === 'warn' ? 'text-amber-700' : 'text-slate-900'
  return (
    <div className="min-w-0 rounded-lg bg-slate-50 px-3 py-2.5">
      <dt className="truncate text-[11px] font-medium text-slate-500">{label}</dt>
      <dd className={`mt-0.5 truncate text-sm font-semibold tabular-nums ${color}`}>{value}</dd>
    </div>
  )
}

/** Barra horizontal proporcional, que cresce ao aparecer. */
export function Meter({ value, max, color, label }: { value: number; max: number; color: string; label?: string }) {
  return (
    <div className="h-2 overflow-hidden rounded-full bg-slate-100" role={label ? 'img' : undefined} aria-label={label} aria-hidden={label ? undefined : true}>
      <div className="h-full origin-left animate-grow rounded-full" style={{ width: `${max > 0 ? Math.min(100, (value / max) * 100) : 0}%`, background: color }} />
    </div>
  )
}
