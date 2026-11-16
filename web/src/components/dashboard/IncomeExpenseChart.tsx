import { useState } from 'react'
import { Bar, BarChart, CartesianGrid, Tooltip, XAxis, YAxis } from 'recharts'
import { useElementSize } from '@/hooks/useElementSize'
import { formatAxisAmount, formatCurrency, monthLabel, shortMonthLabel } from '@/lib/format'
import type { DashboardMonth } from '@/models/dashboard'
import { ChartTooltip } from './ChartTooltip'

const INCOME = 'var(--color-viz-income)'
const EXPENSE = 'var(--color-viz-expense)'

/** Entradas × gastos mês a mês (colunas agrupadas, um eixo só), com a opção de ver como tabela. */
export function IncomeExpenseChart({ months }: { months: DashboardMonth[] }) {
  const [asTable, setAsTable] = useState(false)
  const [chartRef, chart] = useElementSize<HTMLDivElement>()
  const data = months.map((m) => ({ ...m, label: shortMonthLabel(m.year, m.month) }))

  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <header className="mb-3 flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
        <h2 className="font-semibold text-slate-900">
          Entradas e gastos por mês <span className="font-normal text-slate-500">(R$)</span>
        </h2>
        <div className="flex items-center gap-4 text-sm text-slate-600">
          <span className="flex items-center gap-1.5">
            <span className="size-2.5 rounded-sm" style={{ backgroundColor: INCOME }} /> Entradas
          </span>
          <span className="flex items-center gap-1.5">
            <span className="size-2.5 rounded-sm" style={{ backgroundColor: EXPENSE }} /> Gastos
          </span>
          <button onClick={() => setAsTable((v) => !v)} className="min-h-9 rounded-lg px-2 font-medium text-brand-700 hover:bg-brand-50">
            {asTable ? 'Ver gráfico' : 'Ver tabela'}
          </button>
        </div>
      </header>

      {asTable ? (
        <div className="max-h-80 overflow-auto">
          <table className="w-full text-sm tabular-nums">
            <thead className="sticky top-0 bg-white text-left text-xs text-slate-500">
              <tr>
                <th className="py-2 font-medium">Mês</th>
                <th className="py-2 text-right font-medium">Entradas</th>
                <th className="py-2 text-right font-medium">Gastos</th>
                <th className="py-2 text-right font-medium">Saldo</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {months.map((m) => (
                <tr key={`${m.year}-${m.month}`} className={m.hasData ? '' : 'text-slate-400'}>
                  <td className="py-2">{monthLabel(m.year, m.month)}</td>
                  <td className="py-2 text-right">{formatCurrency(m.income)}</td>
                  <td className="py-2 text-right">{formatCurrency(m.expense)}</td>
                  <td className={`py-2 text-right font-medium ${m.balance < 0 ? 'text-red-700' : 'text-slate-900'}`}>{formatCurrency(m.balance)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <div
          ref={chartRef}
          className="h-60 sm:h-72 w-full min-w-0 overflow-hidden"
          role="img"
          aria-label="Gráfico de colunas com entradas e gastos de cada mês do período"
        >
          {chart.width > 0 && (
            <BarChart width={chart.width} height={chart.height} data={data} barGap={2} barCategoryGap="20%" margin={{ top: 4, right: 0, bottom: 0, left: 0 }}>
              <CartesianGrid vertical={false} stroke="var(--color-viz-grid)" />
              <XAxis dataKey="label" tickLine={false} axisLine={false} tick={{ fontSize: 12, fill: '#64748b' }} interval="preserveStartEnd" minTickGap={8} />
              <YAxis tickFormatter={formatAxisAmount} tickLine={false} axisLine={false} width={48} tick={{ fontSize: 12, fill: '#64748b' }} />
              <Tooltip
                cursor={{ fill: '#f1f5f9' }}
                content={({ active, payload }) => {
                  const m = payload?.[0]?.payload as (typeof data)[number] | undefined
                  if (!active || !m) return null
                  return (
                    <ChartTooltip
                      title={monthLabel(m.year, m.month)}
                      rows={[
                        { label: 'Entradas', value: m.income, color: INCOME },
                        { label: 'Gastos', value: m.expense, color: EXPENSE },
                        { label: 'Saldo', value: m.balance },
                      ]}
                    />
                  )
                }}
              />
              <Bar dataKey="income" name="Entradas" fill={INCOME} radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false} />
              <Bar dataKey="expense" name="Gastos" fill={EXPENSE} radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false} />
            </BarChart>
          )}
        </div>
      )}
    </section>
  )
}
