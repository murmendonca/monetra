import { formatCurrency, formatPercent } from '@/lib/format'
import type { DashboardGroup } from '@/models/dashboard'

/** Para onde foi o dinheiro: um grupo por linha, barra proporcional ao maior. */
export function GroupBreakdown({ groups }: { groups: DashboardGroup[] }) {
  const max = Math.max(...groups.map((g) => g.total), 0)

  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <h2 className="mb-3 font-semibold text-slate-900">Gastos por grupo</h2>
      {groups.length === 0 ? (
        <p className="text-sm text-slate-500">Nenhum gasto no período.</p>
      ) : (
        <ul className="space-y-3">
          {groups.map((g) => (
            <li key={g.groupId}>
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span className="truncate font-medium text-slate-800">{g.name}</span>
                <span className="shrink-0 tabular-nums text-slate-900">
                  {formatCurrency(g.total)} <span className="text-slate-500">· {formatPercent(g.share)}</span>
                </span>
              </div>
              <div className="mt-1.5 h-2 rounded-r-full bg-slate-100">
                <div className="h-2 rounded-r-full" style={{ width: `${max ? (g.total / max) * 100 : 0}%`, backgroundColor: 'var(--color-viz-expense)' }} />
              </div>
              <p className="mt-1 text-xs text-slate-500 tabular-nums">média de {formatCurrency(g.monthlyAverage)} por mês</p>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
