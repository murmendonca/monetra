import { formatCurrency, formatPercent } from '@/lib/format'
import type { DashboardGroup } from '@/models/dashboard'
import { Meter } from './Insights'
import { Panel } from './Panel'

/** Para onde foi o dinheiro: um grupo por linha, barra proporcional ao maior, na cor de gastos. */
export function GroupBreakdown({ groups, single }: { groups: DashboardGroup[]; single: boolean }) {
  const max = Math.max(...groups.map((g) => g.total), 0)

  return (
    <Panel title="Por grupo">
      {groups.length === 0 ? (
        <p className="text-sm text-slate-500">Sem gastos.</p>
      ) : (
        <ul className="space-y-3.5">
          {groups.map((g) => (
            <li key={g.groupId} title={single ? undefined : `Média de ${formatCurrency(g.monthlyAverage)} por mês`}>
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span className="truncate text-slate-700">{g.name}</span>
                <span className="shrink-0 tabular-nums">
                  <span className="mr-2 text-xs text-slate-500">{formatPercent(g.share)}</span>
                  <span className="font-semibold text-slate-900">{formatCurrency(g.total)}</span>
                </span>
              </div>
              <div className="mt-1.5">
                <Meter value={g.total} max={max} color="var(--color-viz-expense)" />
              </div>
            </li>
          ))}
        </ul>
      )}
    </Panel>
  )
}
