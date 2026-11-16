import { Bar, BarChart, CartesianGrid, Cell, ReferenceLine, Tooltip, XAxis, YAxis } from 'recharts'
import { useElementSize } from '@/hooks/useElementSize'
import { formatAxisAmount, monthLabel, shortMonthLabel } from '@/lib/format'
import type { DashboardMonth } from '@/models/dashboard'
import { ChartTooltip } from './ChartTooltip'

const POSITIVE = 'var(--color-viz-income)'
const NEGATIVE = 'var(--color-viz-negative)'

/** Saldo de cada mês: acima da linha sobrou dinheiro, abaixo faltou. */
export function BalanceChart({ months }: { months: DashboardMonth[] }) {
  const data = months.map((m) => ({ ...m, label: shortMonthLabel(m.year, m.month) }))
  const [chartRef, chart] = useElementSize<HTMLDivElement>()
  const negative = months.filter((m) => m.hasData && m.balance < 0).length

  return (
    <section className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <header className="mb-3">
        <h2 className="font-semibold text-slate-900">
          Saldo de cada mês <span className="font-normal text-slate-500">(R$)</span>
        </h2>
        <p className="text-sm text-slate-500">
          {negative === 0 ? 'Nenhum mês no vermelho no período.' : negative === 1 ? '1 mês fechou no vermelho.' : `${negative} meses fecharam no vermelho.`}
        </p>
      </header>
      <div ref={chartRef} className="h-48 sm:h-56 w-full min-w-0 overflow-hidden" role="img" aria-label="Gráfico do saldo de cada mês, positivo ou negativo">
        {chart.width > 0 && (
          <BarChart width={chart.width} height={chart.height} data={data} barCategoryGap="25%" margin={{ top: 4, right: 0, bottom: 0, left: 0 }}>
            <CartesianGrid vertical={false} stroke="var(--color-viz-grid)" />
            <XAxis dataKey="label" tickLine={false} axisLine={false} tick={{ fontSize: 12, fill: '#64748b' }} interval="preserveStartEnd" minTickGap={8} />
            <YAxis tickFormatter={formatAxisAmount} tickLine={false} axisLine={false} width={48} tick={{ fontSize: 12, fill: '#64748b' }} />
            <ReferenceLine y={0} stroke="#94a3b8" />
            <Tooltip
              cursor={{ fill: '#f1f5f9' }}
              content={({ active, payload }) => {
                const m = payload?.[0]?.payload as (typeof data)[number] | undefined
                if (!active || !m) return null
                return (
                  <ChartTooltip title={monthLabel(m.year, m.month)} rows={[{ label: 'Saldo', value: m.balance, color: m.balance < 0 ? NEGATIVE : POSITIVE }]} />
                )
              }}
            />
            {/* O arredondado fica sempre na ponta do dado: em cima no positivo, embaixo no negativo. */}
            <Bar dataKey="balance" radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={false}>
              {data.map((m) => (
                <Cell key={m.label} fill={m.balance < 0 ? NEGATIVE : POSITIVE} />
              ))}
            </Bar>
          </BarChart>
        )}
      </div>
    </section>
  )
}
