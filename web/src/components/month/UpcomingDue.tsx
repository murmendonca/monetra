import { useState } from 'react'
import { daysBetween, formatCurrency, todayIso } from '@/lib/format'
import type { Entry } from '@/models/month'

const weekday = new Intl.DateTimeFormat('pt-BR', { weekday: 'short', timeZone: 'UTC' })

const PREVIEW = 6

/** Contas em aberto que vencem nos próximos 7 dias (e as atrasadas), na ordem em que precisam ser pagas. */
export function UpcomingDue({ entries, readOnly, onOpen }: { entries: Entry[]; readOnly: boolean; onOpen: (entry: Entry) => void }) {
  const [expanded, setExpanded] = useState(false)
  const today = todayIso()
  const items = entries
    .filter((e) => e.kind === 'Expense' && e.status !== 'Paid' && e.dueDate !== null && daysBetween(today, e.dueDate) <= 7)
    .sort((a, b) => a.dueDate!.localeCompare(b.dueDate!))

  const total = items.reduce((sum, e) => sum + e.amount, 0)
  // Lista longa (muitos atrasados) não pode empurrar as anotações para fora da tela.
  const shown = expanded ? items : items.slice(0, PREVIEW)
  const hiddenCount = items.length - shown.length

  return (
    <section aria-labelledby="upcoming-title" className="overflow-hidden rounded-xl bg-white ring-1 ring-slate-200/80">
      <header className="flex min-h-12 items-baseline justify-between gap-3 border-b border-slate-100 px-4 py-3">
        <h2 id="upcoming-title" className="font-semibold text-slate-900">
          Próximos 7 dias {items.length > 0 && <span className="font-normal text-slate-400 tabular-nums">{items.length}</span>}
        </h2>
        {items.length > 0 && <span className="text-sm font-semibold tabular-nums text-slate-700">{formatCurrency(total)}</span>}
      </header>

      {items.length === 0 ? (
        <p className="px-4 py-5 text-sm text-slate-500">Nada vencendo nesta semana.</p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {shown.map((entry) => {
            const [y, m, d] = entry.dueDate!.split('-').map(Number)
            const days = daysBetween(today, entry.dueDate!)
            const overdue = entry.status === 'Overdue'
            const soon = !overdue && days <= 1
            const when = overdue ? 'atrasado' : days === 0 ? 'hoje' : days === 1 ? 'amanhã' : weekday.format(new Date(Date.UTC(y, m - 1, d))).replace('.', '')
            const openable = !readOnly || entry.cardId !== null
            const content = (
              <>
                <span
                  className={`flex w-14 shrink-0 flex-col items-center rounded-md py-1 text-[10px] leading-tight font-medium ring-1 ring-slate-200 ring-inset ${
                    overdue ? 'text-red-700' : soon ? 'text-amber-800' : 'text-slate-500'
                  }`}
                >
                  <span className="text-sm font-semibold text-slate-900 tabular-nums">
                    {String(d).padStart(2, '0')}/{String(m).padStart(2, '0')}
                  </span>
                  {when}
                </span>
                <span className="min-w-0 flex-1 truncate text-sm text-slate-800">{entry.description}</span>
                <span className={`shrink-0 text-sm font-semibold whitespace-nowrap tabular-nums ${overdue ? 'text-red-700' : 'text-slate-900'}`}>
                  {formatCurrency(entry.amount)}
                </span>
              </>
            )
            return (
              <li key={entry.id}>
                {openable ? (
                  <button
                    onClick={() => onOpen(entry)}
                    aria-label={`${entry.cardId ? 'Ver fatura' : 'Editar'} ${entry.description}`}
                    className="flex w-full items-center gap-3 px-4 py-2.5 text-left transition-colors hover:bg-slate-50 focus-visible:bg-slate-50 focus-visible:outline-none"
                  >
                    {content}
                  </button>
                ) : (
                  <div className="flex items-center gap-3 px-4 py-2.5">{content}</div>
                )}
              </li>
            )
          })}
        </ul>
      )}

      {(hiddenCount > 0 || expanded) && items.length > PREVIEW && (
        <button
          onClick={() => setExpanded((v) => !v)}
          aria-expanded={expanded}
          className="flex min-h-11 w-full items-center justify-center border-t border-slate-100 text-sm font-medium text-slate-600 transition-colors hover:bg-slate-50 hover:text-brand-700"
        >
          {expanded ? 'Mostrar menos' : `Mostrar mais ${hiddenCount}`}
        </button>
      )}
    </section>
  )
}
