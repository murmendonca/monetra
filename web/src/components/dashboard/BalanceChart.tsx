import { Bar, BarChart, CartesianGrid, Cell, ReferenceLine, Tooltip, XAxis, YAxis } from 'recharts'
import { useElementSize } from '@/hooks/useElementSize'
import { formatAxisAmount, monthLabel, shortMonthLabel } from '@/lib/format'
import type { DashboardMonth } from '@/models/dashboard'
import { ChartTooltip } from './ChartTooltip'
import { CHART_AXIS_TICK, CHART_AXIS_WIDTH, CHART_MARGIN } from './chartStyle'
import { Panel } from './Panel'

const POSITIVE = 'var(--color-viz-income)'
const NEGATIVE = 'var(--color-viz-negative)'

/** Saldo de cada mês: acima da linha sobrou dinheiro, abaixo faltou. */
export function BalanceChart({ months }: { months: DashboardMonth[] }) {
  const [chartRef, chart] = useElementSize<HTMLDivElement>()
  const data = months.map((m) => ({ ...m, label: shortMonthLabel(m.year, m.month) }))
  const negative = months.filter((m) => m.hasData && m.balance < 0).length

  return (
    <Panel
      title="Saldo de cada mês"
      description={
        <>
          {negative === 0 ? 'Nenhum mês no vermelho' : negative === 1 ? '1 mês no vermelho' : `${negative} meses no vermelho`}
          <span className="text-slate-400"> · em R$</span>
        </>
      }
    >
      <div ref={chartRef} className="min-h-60 w-full min-w-0 flex-1 overflow-hidden" role="img" aria-label="Gráfico do saldo de cada mês, positivo ou negativo">
        {chart.width > 0 && (
          <BarChart width={chart.width} height={chart.height} data={data} barCategoryGap="25%" margin={CHART_MARGIN}>
            <CartesianGrid vertical={false} stroke="var(--color-viz-grid)" />
            <XAxis dataKey="label" tickLine={false} axisLine={false} tick={CHART_AXIS_TICK} interval="preserveStartEnd" minTickGap={8} />
            <YAxis tickFormatter={formatAxisAmount} tickLine={false} axisLine={false} width={CHART_AXIS_WIDTH} tick={CHART_AXIS_TICK} />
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
    </Panel>
  )
}
