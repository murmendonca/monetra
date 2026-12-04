import { useState } from 'react'
import { GroupDot } from '@/components/ui/GroupDot'
import { formatCurrency } from '@/lib/format'
import type { DashboardTopExpense } from '@/models/dashboard'
import { Panel } from './Panel'

/** Os gastos que mais pesaram no período, somando a mesma descrição de todos os meses. */
const VISIBLE_ITEMS = 6

/** `groupIds`: nome do grupo → id, para a bolinha ter a mesma cor do grupo no resto do app. */
export function TopExpenses({ items, groupIds }: { items: DashboardTopExpense[]; groupIds: Map<string, number> }) {
  const [showAll, setShowAll] = useState(false)
  const visible = showAll ? items : items.slice(0, VISIBLE_ITEMS)

  return (
    <Panel title="Maiores gastos" description="Mesma descrição somada em todos os meses.">
      {items.length === 0 ? (
        <p className="text-sm text-slate-500">Nenhum gasto no período.</p>
      ) : (
        <ol className="divide-y divide-slate-100">
          {visible.map((item, index) => (
            <li key={item.description} className="flex items-center gap-3 py-2.5 first:pt-0">
              <span className="w-5 shrink-0 text-right text-sm tabular-nums text-slate-400">{index + 1}</span>
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm font-medium text-slate-900">{item.description}</span>
                <span className="flex min-w-0 items-center gap-1.5 text-xs text-slate-500">
                  {groupIds.has(item.groupName) && <GroupDot groupId={groupIds.get(item.groupName)!} size="sm" />}
                  <span className="truncate">
                    {item.groupName} · {item.months === 1 ? '1 mês' : `${item.months} meses`}
                  </span>
                </span>
              </span>
              <span className="shrink-0 text-sm font-semibold tabular-nums text-slate-900">{formatCurrency(item.total)}</span>
            </li>
          ))}
        </ol>
      )}
      {items.length > VISIBLE_ITEMS && (
        <button onClick={() => setShowAll((v) => !v)} className="mt-auto flex min-h-11 items-center text-sm font-medium text-brand-700 hover:underline">
          {showAll ? 'Mostrar menos' : `Ver todos (${items.length})`}
        </button>
      )}
    </Panel>
  )
}
