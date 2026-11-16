import { formatCurrency, formatDayMonth } from '@/lib/format'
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
  onAdd: (groupId: number) => void
}

function details(entry: Entry, paidLabel: string) {
  const parts = [entry.dueDate ? `vence ${formatDayMonth(entry.dueDate)}` : 'sem vencimento']
  if (entry.paidOn) parts.push(`${paidLabel.toLowerCase()} ${formatDayMonth(entry.paidOn)}`)
  if (entry.cardId) parts.push(entry.purchases.length > 0 ? `${entry.purchases.length} compra(s)` : 'toque para detalhar')
  if (entry.undetailedAmount) parts.push(`faltam ${formatCurrency(entry.undetailedAmount)}`)
  if (entry.notes) parts.push(entry.notes)
  return parts.join(' · ')
}

export function EntryList({ groups, entries, readOnly, busyEntryId, onTogglePaid, onEdit, onAdd }: EntryListProps) {
  const visibleGroups = groups.filter((g) => g.active || entries.some((e) => e.groupId === g.id))

  return (
    <div className="space-y-4">
      {visibleGroups.map((group) => {
        const items = entries.filter((e) => e.groupId === group.id)
        const total = items.reduce((sum, e) => sum + e.amount, 0)
        const paidLabel = group.kind === 'Income' ? 'Recebido' : 'Pago'

        return (
          <section key={group.id} className="rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
            <header className="flex items-center gap-3 border-b border-slate-100 py-2 pr-2 pl-4">
              <div className="min-w-0 flex-1">
                <h2 className="truncate font-semibold">{group.name}</h2>
                <p className="text-xs tabular-nums text-slate-500">{formatCurrency(total)}</p>
              </div>
              {!readOnly && (
                <button
                  onClick={() => onAdd(group.id)}
                  aria-label={`Adicionar em ${group.name}`}
                  className="min-h-11 shrink-0 whitespace-nowrap rounded-lg px-3 text-sm font-semibold text-brand-700 hover:bg-brand-50"
                >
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
                  const canOpen = !readOnly || entry.cardId !== null
                  return (
                    <li key={entry.id} className="flex items-center gap-1 pr-3">
                      {/* Área de toque generosa para marcar como pago. */}
                      <label className="flex min-h-14 shrink-0 cursor-pointer items-center justify-center self-stretch pr-2 pl-4">
                        <input
                          type="checkbox"
                          checked={isPaid}
                          disabled={readOnly || busyEntryId === entry.id}
                          onChange={() => onTogglePaid(entry)}
                          aria-label={`${isPaid ? 'Desmarcar' : 'Marcar'} ${entry.description} como ${paidLabel.toLowerCase()}`}
                          className="size-5 accent-emerald-600"
                        />
                      </label>
                      <button
                        className="flex min-w-0 flex-1 items-center gap-3 py-3 text-left disabled:cursor-default"
                        disabled={!canOpen}
                        onClick={() => onEdit(entry)}
                      >
                        <span className="min-w-0 flex-1">
                          <span className={`line-clamp-2 font-medium leading-snug ${isPaid ? 'text-slate-500' : ''}`}>
                            {entry.description}
                          </span>
                          <span className="mt-0.5 flex flex-wrap items-center gap-1">
                            {entry.installmentNumber && entry.installmentTotal && (
                              <span className="rounded bg-indigo-50 px-1.5 text-[11px] font-semibold text-indigo-700 tabular-nums">
                                {entry.installmentNumber}/{entry.installmentTotal}
                              </span>
                            )}
                            {entry.recurrenceId && <span className="rounded bg-sky-50 px-1.5 text-[11px] font-semibold text-sky-700">fixo</span>}
                            <span className="line-clamp-1 text-xs text-slate-500">{details(entry, paidLabel)}</span>
                          </span>
                        </span>
                        <span className="flex shrink-0 flex-col items-end gap-1">
                          <span className="font-semibold tabular-nums">{formatCurrency(entry.amount)}</span>
                          <span className={`rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${status.className}`}>
                            {isPaid ? paidLabel : status.label}
                          </span>
                        </span>
                      </button>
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
