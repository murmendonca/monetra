import { daysBetween, formatCurrency, todayIso } from '@/lib/format'
import { PencilIcon, ReceiptIcon } from '@/components/ui/icons'
import type { Entry } from '@/models/month'

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' })

/** Contas em aberto que vencem nos próximos 7 dias (e as atrasadas), na ordem em que precisam ser pagas. */
export function UpcomingDue({ entries, readOnly, onOpen }: { entries: Entry[]; readOnly: boolean; onOpen: (entry: Entry) => void }) {
  const today = todayIso()
  const items = entries
    .filter((e) => e.kind === 'Expense' && e.status !== 'Paid' && e.dueDate !== null && daysBetween(today, e.dueDate) <= 7)
    .sort((a, b) => a.dueDate!.localeCompare(b.dueDate!))

  const total = items.reduce((sum, e) => sum + e.amount, 0)

  return (
    <section aria-labelledby="upcoming-title" className="overflow-hidden rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
      <header className="flex min-h-12 items-baseline justify-between gap-3 border-b border-slate-100 px-4 py-3">
        <h2 id="upcoming-title" className="font-semibold text-slate-900">
          Próximos 7 dias
        </h2>
        {items.length > 0 && <span className="text-sm font-semibold tabular-nums text-slate-700">{formatCurrency(total)}</span>}
      </header>

      {items.length === 0 ? (
        <p className="px-4 py-5 text-sm text-slate-500">Nada vencendo nesta semana.</p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {items.map((entry) => {
            const [y, m, d] = entry.dueDate!.split('-').map(Number)
            const days = daysBetween(today, entry.dueDate!)
            const overdue = entry.status === 'Overdue'
            const soon = !overdue && days <= 1
            const when = overdue ? 'atrasado' : days === 0 ? 'hoje' : days === 1 ? 'amanhã' : weekday.format(new Date(Date.UTC(y, m - 1, d))).replace('.', '')
            return (
              <li key={entry.id}>
                <div className="flex items-center gap-3 py-2.5 pr-2.5 pl-4">
                  <span
                    className={`flex w-16 shrink-0 flex-col items-center rounded-lg px-1 py-1 text-[11px] leading-tight font-medium ${
                      overdue ? 'bg-red-100 text-red-700' : soon ? 'bg-amber-100 text-amber-800' : 'bg-slate-100 text-slate-500'
                    }`}
                  >
                    <span className={`text-base font-bold tabular-nums ${overdue ? 'text-red-700' : soon ? 'text-amber-900' : 'text-slate-900'}`}>{d}</span>
                    {when}
                  </span>
                  <span className="min-w-0 flex-1 truncate text-sm text-slate-800">{entry.description}</span>
                  <span className={`shrink-0 text-sm font-semibold whitespace-nowrap tabular-nums ${overdue ? 'text-red-700' : 'text-slate-900'}`}>
                    {formatCurrency(entry.amount)}
                  </span>
                  {(!readOnly || entry.cardId !== null) && (
                    <button
                      onClick={() => onOpen(entry)}
                      aria-label={entry.cardId ? `Ver fatura ${entry.description}` : `Editar ${entry.description}`}
                      title={entry.cardId ? 'Ver fatura' : 'Editar'}
                      className="flex size-8 shrink-0 items-center justify-center rounded-lg text-slate-500 ring-1 ring-slate-200 transition-colors hover:bg-slate-100 hover:text-slate-900"
                    >
                      {entry.cardId ? <ReceiptIcon className="size-4" /> : <PencilIcon className="size-4" />}
                    </button>
                  )}
                </div>
              </li>
            )
          })}
        </ul>
      )}
    </section>
  )
}
