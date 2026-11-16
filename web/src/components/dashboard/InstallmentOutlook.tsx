import { useState } from 'react'
import { Bar, BarChart, CartesianGrid, Tooltip, XAxis, YAxis } from 'recharts'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useElementSize } from '@/hooks/useElementSize'
import { formatAxisAmount, formatCurrency, monthLabel, shortMonthLabel } from '@/lib/format'
import { ChartTooltip } from './ChartTooltip'

const EXPENSE = 'var(--color-viz-expense)'
const VISIBLE_ITEMS = 6

/** Saldo devedor das parcelas: quanto falta, até quando, e quanto cai em cada mês daqui para frente. */
export function InstallmentOutlook({ workspaceId }: { workspaceId: number }) {
  const { data, isLoading } = useInstallmentOutlook(workspaceId)
  const [chartRef, chart] = useElementSize<HTMLDivElement>()
  const [showAll, setShowAll] = useState(false)

  if (isLoading) return <div className="h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />
  if (!data) return null

  const months = data.months.map((m) => ({ ...m, label: shortMonthLabel(m.year, m.month) }))
  const items = showAll ? data.items : data.items.slice(0, VISIBLE_ITEMS)
  const imported = data.items.some((i) => i.fromNotes)

  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <h2 className="font-semibold text-slate-900">Parcelas a pagar</h2>

      {data.items.length === 0 ? (
        <p className="mt-1 text-sm text-slate-500">Nenhuma parcela em aberto daqui para frente.</p>
      ) : (
        <>
          <dl className="mt-3 grid grid-cols-2 gap-x-4 gap-y-3 sm:grid-cols-3">
            <div className="min-w-0">
              <dt className="text-xs text-slate-500 sm:text-sm">Falta pagar</dt>
              <dd className="whitespace-nowrap text-base font-bold tracking-tight tabular-nums text-slate-900 sm:text-lg">
                {formatCurrency(data.totalRemaining)}
              </dd>
            </div>
            <div className="min-w-0">
              <dt className="text-xs text-slate-500 sm:text-sm">Termina em</dt>
              <dd className="whitespace-nowrap text-base font-bold tracking-tight text-slate-900 sm:text-lg">
                {data.endYear && data.endMonth ? monthLabel(data.endYear, data.endMonth) : '—'}
              </dd>
            </div>
            <div className="col-span-2 min-w-0 sm:col-span-1">
              <dt className="text-xs text-slate-500 sm:text-sm">Parcelas deste mês</dt>
              <dd className="whitespace-nowrap text-base font-bold tracking-tight tabular-nums text-slate-900 sm:text-lg">
                {formatCurrency(data.currentMonthAmount)}
              </dd>
            </div>
          </dl>

          <h3 className="mt-5 mb-2 text-sm font-semibold text-slate-700">Quanto cai em cada mês (R$)</h3>
          <div ref={chartRef} className="h-44 w-full min-w-0 overflow-hidden sm:h-52" role="img" aria-label="Gráfico do valor das parcelas em cada mês até a última">
            {chart.width > 0 && (
              <BarChart width={chart.width} height={chart.height} data={months} barCategoryGap="20%" margin={{ top: 4, right: 0, bottom: 0, left: 0 }}>
                <CartesianGrid vertical={false} stroke="var(--color-viz-grid)" />
                <XAxis dataKey="label" tickLine={false} axisLine={false} tick={{ fontSize: 12, fill: '#64748b' }} interval="preserveStartEnd" minTickGap={8} />
                <YAxis tickFormatter={formatAxisAmount} tickLine={false} axisLine={false} width={48} tick={{ fontSize: 12, fill: '#64748b' }} />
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

          <ul className="mt-4 divide-y divide-slate-100">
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
            <p className="mt-2 text-xs text-slate-500">
              Parcelas da planilha são estimadas pela última anotação "parcela n/total" de cada lançamento.
            </p>
          )}
        </>
      )}
    </section>
  )
}
