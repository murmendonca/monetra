import { formatCurrency, formatDate } from '@/lib/format'
import type { Entry, EntryStatus, Group } from '@/models/month'

const statusStyle: Record<EntryStatus, { label: string; className: string }> = {
  Paid: { label: 'Pago', className: 'bg-emerald-50 text-emerald-800 ring-emerald-200' },
  Pending: { label: 'Pendente', className: 'bg-slate-100 text-slate-700 ring-slate-200' },
  Overdue: { label: 'Atrasado', className: 'bg-red-50 text-red-800 ring-red-200' },
}

interface EntryListProps {
  groups: Group[]
  entries: Entry[]
  readOnly: boolean
  busyEntryId: number | null
  onTogglePaid: (entry: Entry) => void
  onEdit: (entry: Entry) => void
  onDelete: (entry: Entry) => void
  onAdd: (groupId: number) => void
}

export function EntryList({ groups, entries, readOnly, busyEntryId, onTogglePaid, onEdit, onDelete, onAdd }: EntryListProps) {
  const visibleGroups = groups.filter((g) => g.active || entries.some((e) => e.groupId === g.id))

  return (
    <div className="space-y-4">
      {visibleGroups.map((group) => {
        const items = entries.filter((e) => e.groupId === group.id)
        const total = items.reduce((sum, e) => sum + e.amount, 0)
        const paidLabel = group.kind === 'Income' ? 'Recebido' : 'Pago'

        return (
          <section key={group.id} className="rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
            <header className="flex items-center justify-between gap-3 border-b border-slate-100 px-4 py-3">
              <h2 className="font-semibold">
                {group.name}
                <span className="ml-2 text-sm font-normal tabular-nums text-slate-500">{formatCurrency(total)}</span>
              </h2>
              {!readOnly && (
                <button onClick={() => onAdd(group.id)} className="min-h-10 rounded-lg px-3 text-sm font-semibold text-brand-700 hover:bg-brand-50">
                  + Adicionar
                </button>
              )}
            </header>

            {items.length === 0 ? (
              <p className="px-4 py-3 text-sm text-slate-500">Nenhum lançamento.</p>
            ) : (
              <ul className="divide-y divide-slate-100">
                {items.map((entry) => {
                  const status = statusStyle[entry.status]
                  const isPaid = entry.status === 'Paid'
                  return (
                    <li key={entry.id} className="flex items-center gap-3 px-4 py-3">
                      <input
                        type="checkbox"
                        checked={isPaid}
                        disabled={readOnly || busyEntryId === entry.id}
                        onChange={() => onTogglePaid(entry)}
                        aria-label={`${isPaid ? 'Desmarcar' : 'Marcar'} ${entry.description} como ${paidLabel.toLowerCase()}`}
                        className="size-5 shrink-0 accent-emerald-600"
                      />
                      <button
                        className="min-w-0 flex-1 text-left disabled:cursor-default"
                        disabled={readOnly && !entry.cardId}
                        onClick={() => onEdit(entry)}
                      >
                        <span className={`flex items-center gap-1.5 font-medium ${isPaid ? 'text-slate-500' : ''}`}>
                          <span className="truncate">{entry.description}</span>
                          {entry.installmentNumber && entry.installmentTotal && (
                            <span className="shrink-0 rounded bg-indigo-50 px-1.5 text-[11px] font-semibold text-indigo-700 tabular-nums">
                              {entry.installmentNumber}/{entry.installmentTotal}
                            </span>
                          )}
                          {entry.recurrenceId && (
                            <span className="shrink-0 rounded bg-sky-50 px-1.5 text-[11px] font-semibold text-sky-700">fixo</span>
                          )}
                        </span>
                        <span className="block truncate text-xs text-slate-500">
                          {entry.dueDate ? `vence ${formatDate(entry.dueDate)}` : 'sem vencimento'}
                          {entry.paidOn && ` · ${paidLabel.toLowerCase()} em ${formatDate(entry.paidOn)}`}
                          {entry.cardId && ` · ${entry.purchases.length > 0 ? `${entry.purchases.length} compra(s)` : 'toque para detalhar'}`}
                          {entry.undetailedAmount ? ` · faltam ${formatCurrency(entry.undetailedAmount)}` : ''}
                          {entry.notes && ` · ${entry.notes}`}
                        </span>
                      </button>
                      <div className="flex shrink-0 flex-col items-end gap-1">
                        <span className="font-semibold tabular-nums">{formatCurrency(entry.amount)}</span>
                        <span className={`rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${status.className}`}>
                          {entry.status === 'Paid' ? paidLabel : status.label}
                        </span>
                      </div>
                      {!readOnly && (
                        <button
                          onClick={() => onDelete(entry)}
                          aria-label={`Excluir ${entry.description}`}
                          className="min-h-10 min-w-10 shrink-0 rounded-lg text-slate-400 hover:bg-red-50 hover:text-red-700"
                        >
                          <svg viewBox="0 0 24 24" className="mx-auto size-5" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
                            <path d="M4 7h16M10 11v6M14 11v6M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12M9 7V4h6v3" strokeLinecap="round" strokeLinejoin="round" />
                          </svg>
                        </button>
                      )}
                    </li>
                  )
                })}
              </ul>
            )}
          </section>
        )
      })}
    </div>
  )
}
