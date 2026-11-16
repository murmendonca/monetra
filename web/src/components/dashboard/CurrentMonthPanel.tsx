import { Link } from 'react-router-dom'
import { ChevronRightIcon } from '@/components/ui/icons'
import { useMonth } from '@/hooks/useMonth'
import { formatCurrency, formatDayMonth, monthLabel } from '@/lib/format'
import type { Entry } from '@/models/month'

const UPCOMING_LIMIT = 5

/** O que importa agora: como está o mês corrente e o que vence em seguida. */
export function CurrentMonthPanel({ workspaceId, year, month }: { workspaceId: number; year: number; month: number }) {
  const { data: view, isLoading } = useMonth(workspaceId, year, month)
  const link = `/mes/${year}/${month}`

  if (isLoading) return <div className="h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />

  const detail = view?.detail
  if (!detail) {
    return (
      <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
        <h2 className="font-semibold text-slate-900">{monthLabel(year, month)}</h2>
        <p className="mt-1 text-sm text-slate-500">Este mês ainda não foi aberto.</p>
        <Link to={link} className="mt-3 inline-flex min-h-11 items-center gap-1 rounded-lg font-semibold text-brand-700 hover:underline">
          Abrir o mês <ChevronRightIcon className="size-4" />
        </Link>
      </section>
    )
  }

  const { summary } = detail
  const open = detail.entries
    .filter((e) => e.kind === 'Expense' && e.status !== 'Paid')
    .sort((a, b) => rank(a) - rank(b) || (a.dueDate ?? '9').localeCompare(b.dueDate ?? '9'))
  const toPay = summary.pendingExpense + summary.overdueExpense
  const paidShare = summary.totalExpense > 0 ? summary.paidExpense / summary.totalExpense : 0

  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <header className="flex items-center justify-between gap-3">
        <h2 className="font-semibold text-slate-900">{monthLabel(year, month)}</h2>
        <Link to={link} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold text-brand-700 hover:bg-brand-50">
          Ver mês <ChevronRightIcon className="size-4" />
        </Link>
      </header>

      <dl className="mt-1 grid grid-cols-2 gap-3 min-[380px]:gap-4">
        <div>
          <dt className="text-sm text-slate-500">Saldo previsto</dt>
          <dd className={`whitespace-nowrap text-lg font-bold tracking-tight tabular-nums min-[360px]:text-xl min-[400px]:text-2xl ${summary.balance < 0 ? 'text-red-700' : 'text-emerald-700'}`}>
            {formatCurrency(summary.balance)}
          </dd>
        </div>
        <div>
          <dt className="text-sm text-slate-500">Falta pagar</dt>
          <dd className="whitespace-nowrap text-lg font-bold tracking-tight tabular-nums min-[360px]:text-xl min-[400px]:text-2xl text-slate-900">{formatCurrency(toPay)}</dd>
        </div>
      </dl>

      <div className="mt-3">
        <div className="flex h-2 overflow-hidden rounded-full bg-slate-100" role="img" aria-label={`${Math.round(paidShare * 100)}% dos gastos do mês já pagos`}>
          <div className="bg-emerald-500" style={{ width: `${paidShare * 100}%` }} />
          {summary.overdueExpense > 0 && (
            <div className="bg-red-500" style={{ width: `${(summary.overdueExpense / summary.totalExpense) * 100}%` }} />
          )}
        </div>
        <p className="mt-1.5 text-xs text-slate-500">
          {Math.round(paidShare * 100)}% dos gastos pagos
          {summary.overdueCount > 0 && (
            <span className="font-medium text-red-700">
              {' '}
              · {summary.overdueCount === 1 ? '1 atrasada' : `${summary.overdueCount} atrasadas`}
            </span>
          )}
        </p>
      </div>

      <h3 className="mt-5 mb-1 text-sm font-semibold text-slate-700">Próximos vencimentos</h3>
      {open.length === 0 ? (
        <p className="py-2 text-sm text-emerald-700">Tudo pago neste mês.</p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {open.slice(0, UPCOMING_LIMIT).map((entry) => (
            <li key={entry.id} className="flex items-center gap-3 py-2.5">
              <span className={`w-12 shrink-0 text-xs font-semibold tabular-nums ${entry.status === 'Overdue' ? 'text-red-700' : 'text-slate-500'}`}>
                {entry.dueDate ? formatDayMonth(entry.dueDate) : '—'}
              </span>
              <span className="min-w-0 flex-1 truncate text-sm text-slate-900">
                {entry.description}
                {entry.status === 'Overdue' && <span className="ml-1.5 text-xs font-semibold text-red-700">atrasado</span>}
              </span>
              <span className="shrink-0 text-sm font-semibold tabular-nums text-slate-900">{formatCurrency(entry.amount)}</span>
            </li>
          ))}
        </ul>
      )}
      {open.length > UPCOMING_LIMIT && (
        <Link to={link} className="mt-1 block text-sm font-medium text-brand-700 hover:underline">
          e mais {open.length - UPCOMING_LIMIT} em aberto
        </Link>
      )}
    </section>
  )
}

function rank(entry: Entry) {
  return entry.status === 'Overdue' ? 0 : 1
}
