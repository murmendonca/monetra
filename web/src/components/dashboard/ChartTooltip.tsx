import { formatCurrency } from '@/lib/format'

export interface TooltipRow {
  label: string
  value: number
  color?: string
}

/** Caixa do tooltip dos gráficos: título + linhas com marcador de cor ao lado do texto. */
export function ChartTooltip({ title, rows }: { title: string; rows: TooltipRow[] }) {
  return (
    <div className="min-w-44 rounded-lg bg-white px-3 py-2 text-sm shadow-lg ring-1 ring-slate-200">
      <p className="mb-1 font-semibold text-slate-900">{title}</p>
      {rows.map((row) => (
        <p key={row.label} className="flex items-center justify-between gap-4 text-slate-600">
          <span className="flex items-center gap-1.5">
            {row.color && <span className="size-2.5 rounded-sm" style={{ backgroundColor: row.color }} />}
            {row.label}
          </span>
          <span className="font-medium tabular-nums text-slate-900">{formatCurrency(row.value)}</span>
        </p>
      ))}
    </div>
  )
}
