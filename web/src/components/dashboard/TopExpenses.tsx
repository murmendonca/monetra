import { formatCurrency } from '@/lib/format'
import type { DashboardTopExpense } from '@/models/dashboard'

/** Os gastos que mais pesaram no período, somando a mesma descrição de todos os meses. */
export function TopExpenses({ items }: { items: DashboardTopExpense[] }) {
  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <h2 className="mb-1 font-semibold text-slate-900">Maiores gastos</h2>
      <p className="mb-3 text-sm text-slate-500">Mesma descrição somada em todos os meses.</p>
      {items.length === 0 ? (
        <p className="text-sm text-slate-500">Nenhum gasto no período.</p>
      ) : (
        <ol className="divide-y divide-slate-100">
          {items.map((item, index) => (
            <li key={item.description} className="flex items-center gap-3 py-2.5">
              <span className="w-5 shrink-0 text-right text-sm tabular-nums text-slate-400">{index + 1}</span>
              <span className="min-w-0 flex-1">
                <span className="block truncate text-sm font-medium text-slate-900">{item.description}</span>
                <span className="block truncate text-xs text-slate-500">
                  {item.groupName} · {item.months === 1 ? '1 mês' : `${item.months} meses`}
                </span>
              </span>
              <span className="shrink-0 text-sm font-semibold tabular-nums text-slate-900">{formatCurrency(item.total)}</span>
            </li>
          ))}
        </ol>
      )}
    </section>
  )
}
