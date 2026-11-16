import { useState } from 'react'
import { CheckIcon, ChevronDownIcon, PlusIcon } from '@/components/ui/icons'
import { formatCurrency, formatDayMonth } from '@/lib/format'
import type { Entry, Group } from '@/models/month'

type Filter = 'all' | 'open' | 'paid'

interface EntryListProps {
  groups: Group[]
  entries: Entry[]
  readOnly: boolean
  busyEntryId: number | null
  onTogglePaid: (entry: Entry) => void
  onEdit: (entry: Entry) => void
  onAdd: (groupId: number) => void
}

const filterMatches: Record<Filter, (e: Entry) => boolean> = {
  all: () => true,
  open: (e) => e.status !== 'Paid',
  paid: (e) => e.status === 'Paid',
}

const expandedKey = 'monetra.month.expandedGroups'

function readExpanded(): Set<number> {
  try {
    const raw = sessionStorage.getItem(expandedKey)
    return new Set(raw ? (JSON.parse(raw) as number[]) : [])
  } catch {
    return new Set()
  }
}

function writeExpanded(ids: Set<number>) {
  try {
    sessionStorage.setItem(expandedKey, JSON.stringify([...ids]))
  } catch {
    // Sem armazenamento (aba privada): só não lembra entre os meses.
  }
}

function details(entry: Entry, paidLabel: string) {
  const parts: string[] = []
  if (entry.paidOn) parts.push(`${paidLabel} ${formatDayMonth(entry.paidOn)}`)
  else parts.push(entry.dueDate ? `vence ${formatDayMonth(entry.dueDate)}` : 'sem vencimento')
  if (entry.cardId) parts.push(entry.purchases.length > 0 ? `${entry.purchases.length} compra(s)` : 'toque para detalhar')
  if (entry.undetailedAmount) parts.push(`faltam ${formatCurrency(entry.undetailedAmount)}`)
  if (entry.notes) parts.push(entry.notes)
  return parts.join(' · ')
}

export function EntryList({ groups, entries, readOnly, busyEntryId, onTogglePaid, onEdit, onAdd }: EntryListProps) {
  const [filter, setFilter] = useState<Filter>('all')
  // Grupos começam recolhidos (o cabeçalho já mostra total e quanto falta); os abertos são lembrados entre os meses.
  const [expanded, setExpandedState] = useState<Set<number>>(readExpanded)

  function setExpanded(update: (current: Set<number>) => Set<number>) {
    setExpandedState((current) => {
      const next = update(current)
      writeExpanded(next)
      return next
    })
  }

  const counts = {
    all: entries.length,
    open: entries.filter(filterMatches.open).length,
    paid: entries.filter(filterMatches.paid).length,
  }

  const visibleGroups = groups
    .filter((g) => g.active || entries.some((e) => e.groupId === g.id))
    .map((group) => {
      const all = entries.filter((e) => e.groupId === group.id)
      return { group, all, items: all.filter(filterMatches[filter]) }
    })
    .filter(({ items }) => filter === 'all' || items.length > 0)

  const allOpen = visibleGroups.every(({ group }) => expanded.has(group.id))

  function toggle(groupId: number) {
    setExpanded((current) => {
      const next = new Set(current)
      if (next.has(groupId)) next.delete(groupId)
      else next.add(groupId)
      return next
    })
  }

  function toggleAll() {
    setExpanded(() => (allOpen ? new Set() : new Set(visibleGroups.map(({ group }) => group.id))))
  }

  return (
    <div className="space-y-3">
      <div className="flex items-center gap-2">
        <div role="radiogroup" aria-label="Mostrar lançamentos" className="flex min-w-0 flex-1 rounded-lg bg-slate-200/70 p-0.5 text-sm sm:flex-none">
          {(
            [
              ['all', 'Todos'],
              ['open', 'A pagar'],
              ['paid', 'Pagos'],
            ] as const
          ).map(([value, label]) => (
            <button
              key={value}
              role="radio"
              aria-checked={filter === value}
              onClick={() => setFilter(value)}
              className={`min-h-9 min-w-0 flex-1 whitespace-nowrap rounded-md px-1.5 font-medium transition-colors sm:flex-none sm:px-3 ${
                filter === value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              {label} <span className="hidden tabular-nums text-slate-400 min-[360px]:inline">{counts[value]}</span>
            </button>
          ))}
        </div>
        {filter === 'all' && visibleGroups.length > 0 && (
          <button
            onClick={toggleAll}
            aria-label={allOpen ? 'Recolher todos os grupos' : 'Abrir todos os grupos'}
            className="ml-auto min-h-9 shrink-0 whitespace-nowrap rounded-lg px-2 text-sm font-medium text-brand-700 hover:bg-brand-50"
          >
            {allOpen ? 'Recolher' : 'Abrir'}
            <span className="hidden sm:inline"> tudo</span>
          </button>
        )}
      </div>

      {visibleGroups.length === 0 && (
        <p className="rounded-xl bg-white px-4 py-6 text-center text-sm text-slate-500 ring-1 ring-slate-200">
          {filter === 'open' ? 'Nada a pagar neste mês.' : 'Nenhum lançamento pago ainda.'}
        </p>
      )}

      {visibleGroups.map(({ group, all, items }) => {
        const isIncome = group.kind === 'Income'
        const paidLabel = isIncome ? 'recebido' : 'pago'
        const total = all.reduce((sum, e) => sum + e.amount, 0)
        const open = all.filter((e) => e.status !== 'Paid').reduce((sum, e) => sum + e.amount, 0)
        const hasOverdue = all.some((e) => e.status === 'Overdue')
        const isOpen = filter !== 'all' || expanded.has(group.id)
        const panelId = `group-${group.id}`

        return (
          <section key={group.id} className="overflow-hidden rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
            <h2>
              <button
                onClick={() => filter === 'all' && toggle(group.id)}
                aria-expanded={isOpen}
                aria-controls={panelId}
                className="flex min-h-14 w-full items-center gap-3 px-4 py-2.5 text-left hover:bg-slate-50"
              >
                <ChevronDownIcon
                  className={`size-4 shrink-0 text-slate-400 transition-transform duration-200 ${isOpen ? '' : '-rotate-90'} ${filter !== 'all' ? 'invisible' : ''}`}
                />
                <span className="min-w-0 flex-1">
                  <span className="block truncate font-semibold text-slate-900">{group.name}</span>
                  <span className="block truncate text-xs text-slate-500">
                    {all.length === 0 ? 'nenhum lançamento' : all.length === 1 ? '1 lançamento' : `${all.length} lançamentos`}
                  </span>
                </span>
                <span className="shrink-0 text-right">
                  <span className="block font-semibold tabular-nums text-slate-900">{formatCurrency(total)}</span>
                  {all.length > 0 && (
                    <span className={`block text-xs tabular-nums ${open === 0 ? 'text-emerald-700' : hasOverdue ? 'text-red-700' : 'text-slate-500'}`}>
                      {open === 0 ? (
                        <span className="inline-flex items-center gap-0.5">
                          <CheckIcon className="size-3.5" /> tudo {paidLabel}
                        </span>
                      ) : (
                        `${formatCurrency(open)} ${isIncome ? 'a receber' : 'a pagar'}`
                      )}
                    </span>
                  )}
                </span>
              </button>
            </h2>

            {isOpen && (
              <div id={panelId} className="border-t border-slate-100">
                {items.length > 0 && (
                  <ul className="divide-y divide-slate-100">
                    {items.map((entry) => {
                      const isPaid = entry.status === 'Paid'
                      const isOverdue = entry.status === 'Overdue'
                      const canOpen = !readOnly || entry.cardId !== null
                      return (
                        <li key={entry.id} className="flex items-stretch">
                          {/* Área de toque generosa para marcar como pago. */}
                          <label className="flex min-h-12 w-12 shrink-0 cursor-pointer items-center justify-center">
                            <input
                              type="checkbox"
                              checked={isPaid}
                              disabled={readOnly || busyEntryId === entry.id}
                              onChange={() => onTogglePaid(entry)}
                              aria-label={`${isPaid ? 'Desmarcar' : 'Marcar'} ${entry.description} como ${paidLabel}`}
                              className="size-5 cursor-pointer accent-emerald-600 disabled:cursor-default"
                            />
                          </label>
                          <button
                            className="flex min-w-0 flex-1 items-center gap-3 py-2 pr-4 text-left enabled:hover:bg-slate-50 disabled:cursor-default"
                            disabled={!canOpen}
                            onClick={() => onEdit(entry)}
                          >
                            <span className="min-w-0 flex-1">
                              <span className={`block truncate text-[15px] leading-snug ${isPaid ? 'text-slate-500' : 'font-medium text-slate-900'}`}>
                                {entry.description}
                              </span>
                              <span className="mt-0.5 flex min-w-0 items-center gap-1.5 text-xs text-slate-500">
                                {entry.installmentNumber && entry.installmentTotal && (
                                  <span className="shrink-0 rounded bg-indigo-50 px-1.5 font-semibold text-indigo-700 tabular-nums">
                                    {entry.installmentNumber}/{entry.installmentTotal}
                                  </span>
                                )}
                                {entry.recurrenceId && <span className="shrink-0 rounded bg-sky-50 px-1.5 font-semibold text-sky-700">fixo</span>}
                                {isOverdue && <span className="shrink-0 font-semibold text-red-700">atrasado</span>}
                                <span className="truncate">{details(entry, paidLabel)}</span>
                              </span>
                            </span>
                            <span
                              className={`shrink-0 tabular-nums ${isPaid ? 'text-slate-400' : isOverdue ? 'font-semibold text-red-700' : 'font-semibold text-slate-900'}`}
                            >
                              {formatCurrency(entry.amount)}
                            </span>
                          </button>
                        </li>
                      )
                    })}
                  </ul>
                )}
                {!readOnly && filter === 'all' && (
                  <button
                    onClick={() => onAdd(group.id)}
                    className={`flex min-h-11 w-full items-center gap-2 px-4 text-sm font-medium text-brand-700 hover:bg-brand-50 ${items.length > 0 ? 'border-t border-slate-100' : ''}`}
                  >
                    <PlusIcon className="size-4" /> Adicionar em {group.name}
                  </button>
                )}
              </div>
            )}
          </section>
        )
      })}
    </div>
  )
}
