import { GroupDot } from '@/components/ui/GroupDot'
import { formatCurrency, formatPercent } from '@/lib/format'
import { groupColor } from '@/lib/groupColor'
import type { DashboardGroup } from '@/models/dashboard'
import { Panel } from './Panel'

/** Para onde foi o dinheiro: um grupo por linha, barra proporcional ao maior. */
export function GroupBreakdown({ groups, single }: { groups: DashboardGroup[]; single: boolean }) {
  const max = Math.max(...groups.map((g) => g.total), 0)

  return (
    <Panel title="Gastos por grupo" description={single ? 'Participação no total do mês.' : 'Participação no total e média por mês.'}>
      {groups.length === 0 ? (
        <p className="text-sm text-slate-500">Nenhum gasto no período.</p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {groups.map((g) => (
            <li key={g.groupId} className="py-3 first:pt-0">
              <div className="flex items-baseline justify-between gap-3 text-sm">
                <span className="flex min-w-0 items-center gap-2">
                  <GroupDot groupId={g.groupId} />
                  <span className="truncate font-medium text-slate-900">{g.name}</span>
                </span>
                <span className="shrink-0 font-semibold tabular-nums text-slate-900">{formatCurrency(g.total)}</span>
              </div>
              <div className="mt-2 h-2 rounded-r-full bg-slate-100">
                <div className="h-2 rounded-r-full" style={{ width: `${max ? (g.total / max) * 100 : 0}%`, backgroundColor: groupColor(g.groupId) }} />
              </div>
              <div className="mt-1.5 flex justify-between gap-3 text-xs tabular-nums text-slate-500">
                <span>{formatPercent(g.share)} do total</span>
                {!single && <span>média de {formatCurrency(g.monthlyAverage)}/mês</span>}
              </div>
            </li>
          ))}
        </ul>
      )}
    </Panel>
  )
}
