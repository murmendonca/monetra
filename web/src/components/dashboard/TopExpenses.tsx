import { useState } from 'react'
import { formatCurrency } from '@/lib/format'
import type { DashboardTopExpense } from '@/models/dashboard'
import { Panel } from './Panel'

const VISIBLE_ITEMS = 6

/** Os gastos que mais pesaram no período (a mesma descrição somada em todos os meses), em ranking. */
export function TopExpenses({ items }: { items: DashboardTopExpense[] }) {
  const [showAll, setShowAll] = useState(false)
  const visible = showAll ? items : items.slice(0, VISIBLE_ITEMS)
  const max = Math.max(0, ...items.map((i) => i.total))

  return (
    <Panel title="Maiores gastos">
      {items.length === 0 ? (
        <p className="text-sm text-slate-500">Sem gastos.</p>
      ) : (
        <ol className="divide-y divide-slate-100">
          {visible.map((item, index) => (
            <li key={item.description} className="flex items-center gap-3 py-2 first:pt-0" title={`${item.groupName} · ${item.months === 1 ? '1 mês' : `${item.months} meses`}`}>
              <span className="w-4 shrink-0 text-right text-xs text-slate-400 tabular-nums">{index + 1}</span>
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm text-slate-900">{item.description}</span>
                {/* Peso em relação ao maior: leitura rápida sem mais texto. */}
                <span aria-hidden="true" className="mt-1 block h-1 overflow-hidden rounded-full bg-slate-100">
                  <span className="block h-full origin-left animate-grow rounded-full bg-slate-400" style={{ width: `${max ? (item.total / max) * 100 : 0}%` }} />
                </span>
              </span>
              <span className="shrink-0 text-sm font-semibold text-slate-900 tabular-nums">{formatCurrency(item.total)}</span>
            </li>
          ))}
        </ol>
      )}
      {items.length > VISIBLE_ITEMS && (
        <button onClick={() => setShowAll((v) => !v)} className="mt-auto flex min-h-10 items-center text-sm font-medium text-brand-700 hover:underline">
          {showAll ? 'Mostrar menos' : `Ver todos (${items.length})`}
        </button>
      )}
    </Panel>
  )
}
