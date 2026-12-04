import { useState } from 'react'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useRecurrences } from '@/hooks/useTemplates'
import { ChevronRightIcon } from '@/components/ui/icons'
import { formatCurrency, monthLabel } from '@/lib/format'
import { Figure } from './Figure'
import { Panel } from './Panel'

const VISIBLE_ITEMS = 4

/**
 * Compromissos que se repetem: quanto vai em fixos todo mês e o saldo devedor das parcelas (quanto falta,
 * até quando e quanto cai em cada mês). "Gerenciar" abre a lista completa para criar, editar e encerrar.
 */
export function InstallmentOutlook({ workspaceId, onManage }: { workspaceId: number; onManage: () => void }) {
  const { data, isLoading } = useInstallmentOutlook(workspaceId)
  const recurrences = useRecurrences(workspaceId)
  const fixedActive = recurrences.data?.filter((r) => r.active && r.kind === 'Expense') ?? []
  const monthlyFixed = fixedActive.reduce((sum, r) => sum + r.amount, 0)
  const [showAll, setShowAll] = useState(false)

  if (isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />
  if (!data) return null

  const items = showAll ? data.items : data.items.slice(0, VISIBLE_ITEMS)
  const imported = data.items.some((i) => i.fromNotes)

  return (
    <Panel
      title="Fixos e parcelas"
      description="Do mês atual em diante."
      actions={
        <button onClick={onManage} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold whitespace-nowrap text-brand-700 hover:bg-brand-50">
          Gerenciar <ChevronRightIcon className="size-4" />
        </button>
      }
    >
      <dl className="grid grid-cols-2 gap-4">
        <Figure label="Fixos por mês" value={formatCurrency(monthlyFixed)} hint={fixedActive.length === 1 ? '1 despesa fixa' : `${fixedActive.length} despesas fixas`} />
        <Figure
          label="Parcelas a pagar"
          value={formatCurrency(data.totalRemaining)}
          hint={data.endYear && data.endMonth ? `até ${monthLabel(data.endYear, data.endMonth).toLowerCase()}` : 'nenhuma em aberto'}
        />
      </dl>

      {data.items.length > 0 && (
        <>
          <div className="mt-5 flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5 border-t border-slate-100 pt-4">
            <h3 className="text-sm font-semibold whitespace-nowrap text-slate-900">Parcelas em andamento</h3>
            <span className="shrink-0 text-xs text-slate-500 tabular-nums">{formatCurrency(data.currentMonthAmount)} neste mês</span>
          </div>
          <ul className="mt-1 divide-y divide-slate-100">
            {items.map((item) => (
              <li key={`${item.description}-${item.lastYear}-${item.lastMonth}`} className="flex items-center gap-3 py-2.5">
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-sm font-medium text-slate-900">{item.description}</span>
                  <span className="block truncate text-xs text-slate-500">
                    {item.remainingInstallments}× {formatCurrency(item.installmentAmount)} · até {monthLabel(item.lastYear, item.lastMonth).toLowerCase()}
                  </span>
                </span>
                <span className="shrink-0 text-sm font-semibold tabular-nums text-slate-900">{formatCurrency(item.remainingAmount)}</span>
              </li>
            ))}
          </ul>
          {data.items.length > VISIBLE_ITEMS && (
            <button onClick={() => setShowAll((v) => !v)} className="mt-1 flex min-h-11 items-center self-start text-sm font-medium text-brand-700 hover:underline">
              {showAll ? 'Mostrar menos' : `Ver todas (${data.items.length})`}
            </button>
          )}
          {imported && <p className="mt-2 text-xs text-slate-500">Parcelas da planilha são estimadas pela última anotação "parcela n/total" de cada lançamento.</p>}
        </>
      )}
    </Panel>
  )
}
