import { useState } from 'react'
import { Bar, BarChart, CartesianGrid, Tooltip, XAxis, YAxis } from 'recharts'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useRecurrences } from '@/hooks/useTemplates'
import { useElementSize } from '@/hooks/useElementSize'
import { formatAxisAmount, formatCurrency, monthLabel, shortMonthLabel } from '@/lib/format'
import { ChartTooltip } from './ChartTooltip'
import { CHART_AXIS_TICK, CHART_AXIS_WIDTH, CHART_MARGIN } from './chartStyle'
import { Figure } from './Figure'
import { Panel } from './Panel'

const EXPENSE = 'var(--color-viz-expense)'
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
  const [chartRef, chart] = useElementSize<HTMLDivElement>()
  const [showAll, setShowAll] = useState(false)

  if (isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />
  if (!data) return null

  const months = data.months.map((m) => ({ ...m, label: shortMonthLabel(m.year, m.month) }))
  const items = showAll ? data.items : data.items.slice(0, VISIBLE_ITEMS)
  const imported = data.items.some((i) => i.fromNotes)

  return (
    <Panel
      title="Fixos e parcelas"
      description="Do mês atual em diante."
      actions={
        <button onClick={onManage} className="min-h-11 rounded-lg px-2 text-sm font-semibold text-brand-700 hover:bg-brand-50">
          Gerenciar
        </button>
      }
    >
      <dl className="grid grid-cols-2 gap-4">
        <Figure
          label="Fixos por mês"
          value={formatCurrency(monthlyFixed)}
          hint={fixedActive.length === 1 ? '1 despesa fixa' : `${fixedActive.length} despesas fixas`}
        />
        <Figure
          label="Parcelas a pagar"
          value={formatCurrency(data.totalRemaining)}
          hint={data.endYear && data.endMonth ? `até ${monthLabel(data.endYear, data.endMonth).toLowerCase()}` : 'nenhuma em aberto'}
        />
      </dl>

      {data.items.length > 0 && (
        <>

          <h3 className="mt-5 mb-2 text-sm font-semibold text-slate-700">
            Parcelas em cada mês <span className="font-normal text-slate-400">· {formatCurrency(data.currentMonthAmount)} neste mês</span>
          </h3>
          <div ref={chartRef} className="h-40 w-full min-w-0 overflow-hidden" role="img" aria-label="Gráfico do valor das parcelas em cada mês até a última">
            {chart.width > 0 && (
              <BarChart width={chart.width} height={chart.height} data={months} barCategoryGap="20%" margin={CHART_MARGIN}>
                <CartesianGrid vertical={false} stroke="var(--color-viz-grid)" />
                <XAxis dataKey="label" tickLine={false} axisLine={false} tick={CHART_AXIS_TICK} interval="preserveStartEnd" minTickGap={8} />
                <YAxis tickFormatter={formatAxisAmount} tickLine={false} axisLine={false} width={CHART_AXIS_WIDTH} tick={CHART_AXIS_TICK} />
                <Tooltip
                  cursor={{ fill: '#f1f5f9' }}
                  content={({ active, payload }) => {
                    const m = payload?.[0]?.payload as (typeof months)[number] | undefined
                    if (!active || !m) return null
                    return <ChartTooltip title={monthLabel(m.year, m.month)} rows={[{ label: 'Parcelas', value: m.amount, color: EXPENSE }]} />
                  }}
                />
                <Bar dataKey="amount" fill={EXPENSE} radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false} />
              </BarChart>
            )}
          </div>

          <ul className="mt-3 divide-y divide-slate-100">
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
            <button onClick={() => setShowAll((v) => !v)} className="mt-1 min-h-11 text-sm font-medium text-brand-700 hover:underline">
              {showAll ? 'Mostrar menos' : `Ver todas (${data.items.length})`}
            </button>
          )}
          {imported && (
            <p className="mt-auto pt-2 text-xs text-slate-500">Parcelas da planilha são estimadas pela última anotação "parcela n/total" de cada lançamento.</p>
          )}
        </>
      )}
    </Panel>
  )
}
