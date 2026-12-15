import { useState } from 'react'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useRecurrences } from '@/hooks/useTemplates'
import { ChevronRightIcon } from '@/components/ui/icons'
import { formatCurrency, monthLabel } from '@/lib/format'
import { Panel, Tag } from './Panel'

const VISIBLE_ITEMS = 4
const CHART_MONTHS = 12

const shortMonth = new Intl.DateTimeFormat('pt-BR', { month: 'short', timeZone: 'UTC' })
const monthShort = (year: number, month: number) => shortMonth.format(new Date(Date.UTC(year, month - 1, 1))).replace('.', '')

/**
 * Compromissos que se repetem: fixos por mês, saldo das parcelas, quanto cai em cada um dos próximos meses
 * (colunas) e as parcelas em andamento. "Gerenciar" abre a lista completa para criar, editar e encerrar.
 */
export function InstallmentOutlook({ workspaceId, onManage }: { workspaceId: number; onManage: () => void }) {
  const { data, isLoading } = useInstallmentOutlook(workspaceId)
  const recurrences = useRecurrences(workspaceId)
  const fixedActive = recurrences.data?.filter((r) => r.active && r.kind === 'Expense') ?? []
  const monthlyFixed = fixedActive.reduce((sum, r) => sum + r.amount, 0)
  const [showAll, setShowAll] = useState(false)
  const [hover, setHover] = useState<number | null>(null)

  if (isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />
  if (!data) return null

  const items = showAll ? data.items : data.items.slice(0, VISIBLE_ITEMS)
  const imported = data.items.some((i) => i.fromNotes)
  const months = data.months.slice(0, CHART_MONTHS)
  const peak = Math.max(0, ...months.map((m) => m.amount))
  const shown = hover !== null ? months[hover] : null

  return (
    <Panel
      title="Fixos e parcelas"
      meta={imported ? <Tag title='Parcelas da planilha são estimadas pela última anotação "parcela n/total" de cada lançamento.'>estimadas</Tag> : undefined}
      actions={
        <button onClick={onManage} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold whitespace-nowrap text-brand-700 hover:bg-brand-50">
          Gerenciar <ChevronRightIcon className="size-4" />
        </button>
      }
    >
      <dl className="grid grid-cols-2 gap-2">
        <div className="min-w-0 rounded-lg bg-slate-50 px-3 py-2.5">
          <dt className="text-[11px] font-medium text-slate-500">Fixos por mês</dt>
          <dd className="mt-0.5 truncate text-base font-semibold text-slate-900 tabular-nums min-[400px]:text-lg">{formatCurrency(monthlyFixed)}</dd>
          <dd className="text-[11px] text-slate-500 tabular-nums">{fixedActive.length === 1 ? '1 fixo' : `${fixedActive.length} fixos`}</dd>
        </div>
        <div className="min-w-0 rounded-lg bg-slate-50 px-3 py-2.5">
          <dt className="text-[11px] font-medium text-slate-500">Parcelas a pagar</dt>
          <dd className="mt-0.5 truncate text-base font-semibold text-slate-900 tabular-nums min-[400px]:text-lg">{formatCurrency(data.totalRemaining)}</dd>
          <dd className="text-[11px] text-slate-500 tabular-nums">
            {data.endYear && data.endMonth ? `até ${monthShort(data.endYear, data.endMonth)}/${String(data.endYear).slice(2)}` : 'nenhuma'}
          </dd>
        </div>
      </dl>

      {months.length > 1 && peak > 0 && (
        <figure className="mt-4">
          <figcaption className="flex items-baseline justify-between text-xs text-slate-500">
            <span>Parcelas por mês</span>
            <span className="font-medium text-slate-700 tabular-nums">
              {shown ? `${monthLabel(shown.year, shown.month)} · ${formatCurrency(shown.amount)}` : `${formatCurrency(data.currentMonthAmount)} neste mês`}
            </span>
          </figcaption>
          {/* Uma série só: sem legenda; o valor de cada mês aparece ao passar o mouse ou focar. */}
          <div className="mt-2 flex h-16 items-end gap-0.5" onMouseLeave={() => setHover(null)}>
            {months.map((m, i) => (
              <span
                key={`${m.year}-${m.month}`}
                tabIndex={0}
                aria-label={`${monthLabel(m.year, m.month)}: ${formatCurrency(m.amount)}`}
                onMouseEnter={() => setHover(i)}
                onFocus={() => setHover(i)}
                onBlur={() => setHover(null)}
                className="flex h-full min-w-0 flex-1 items-end justify-center rounded-sm outline-none focus-visible:ring-2 focus-visible:ring-brand-600"
              >
                <span
                  className="w-full max-w-4 origin-bottom animate-grow-y rounded-t-[4px] bg-brand-600 transition-opacity"
                  style={{ height: `${Math.max(4, (m.amount / peak) * 100)}%`, opacity: hover === null || hover === i ? 1 : 0.4, animationDelay: `${i * 30}ms` }}
                />
              </span>
            ))}
          </div>
          <div className="mt-1 flex justify-between text-[11px] text-slate-400" aria-hidden="true">
            <span>{monthShort(months[0].year, months[0].month)}</span>
            <span>{monthShort(months[months.length - 1].year, months[months.length - 1].month)}</span>
          </div>
        </figure>
      )}

      {data.items.length > 0 && (
        <>
          <ul className="mt-4 divide-y divide-slate-100 border-t border-slate-100">
            {items.map((item) => (
              <li key={`${item.description}-${item.lastYear}-${item.lastMonth}`} className="flex items-center gap-3 py-2">
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-sm text-slate-900">{item.description}</span>
                  <span className="block truncate text-xs text-slate-500 tabular-nums">
                    {item.variableAmounts
                      ? `${item.remainingInstallments} parcelas de valores diferentes`
                      : `${item.remainingInstallments}× ${formatCurrency(item.installmentAmount)}`}
                  </span>
                </span>
                <span className="shrink-0 text-sm font-semibold text-slate-900 tabular-nums">{formatCurrency(item.remainingAmount)}</span>
              </li>
            ))}
          </ul>
          {data.items.length > VISIBLE_ITEMS && (
            <button onClick={() => setShowAll((v) => !v)} className="flex min-h-10 items-center self-start text-sm font-medium text-brand-700 hover:underline">
              {showAll ? 'Mostrar menos' : `Ver todas (${data.items.length})`}
            </button>
          )}
        </>
      )}
    </Panel>
  )
}
