import { useState } from 'react'
import { formatCurrency, formatPercent, monthLabel } from '@/lib/format'
import type { Dashboard } from '@/models/dashboard'
import { InsightList, type Insight } from './Insights'
import { Panel } from './Panel'

const VISIBLE_MONTHS = 6

/** Leitura do período em frases (em quantos meses sobrou, o mês mais caro, para onde vai o dinheiro) e uma lista mês a mês. */
/** `single`: período de um mês só; a lista mês a mês some (teria uma linha) e o resumo ocupa a largura toda. */
export function PeriodSummary({ data, single }: { data: Dashboard; single: boolean }) {
  const [showAll, setShowAll] = useState(false)
  const months = data.months.filter((m) => m.hasData).reverse()
  const visible = showAll ? months : months.slice(0, VISIBLE_MONTHS)

  const insights: Insight[] = []
  const positive = months.filter((m) => m.balance >= 0).length
  insights.push({
    key: 'balance',
    tone: positive === months.length ? 'success' : positive >= months.length / 2 ? 'warning' : 'danger',
    text: months.length === 1 ? (positive === 1 ? 'Saldo do mês no azul.' : 'Saldo do mês no vermelho.') : `Sobrou dinheiro em ${positive} de ${months.length} meses.`,
  })
  const priciest = months.reduce<(typeof months)[number] | undefined>((max, m) => (!max || m.expense > max.expense ? m : max), undefined)
  if (priciest && months.length > 1)
    insights.push({
      key: 'priciest',
      tone: 'neutral',
      text: `Mês com mais gastos: ${monthLabel(priciest.year, priciest.month).toLowerCase()} (${formatCurrency(priciest.expense)}).`,
    })
  const only = single ? months[0] : undefined
  if (only && only.expense > 0) {
    const share = only.paidExpense / only.expense
    insights.push({
      key: 'paid',
      tone: share >= 1 ? 'success' : 'neutral',
      text: share >= 1 ? 'Todos os gastos do mês já foram pagos.' : `${formatPercent(share)} dos gastos já pagos; faltam ${formatCurrency(only.expense - only.paidExpense)}.`,
    })
  }
  const topGroup = data.groups[0]
  if (topGroup) insights.push({ key: 'group', tone: 'neutral', text: `${topGroup.name} leva ${formatPercent(topGroup.share)} dos gastos.` })
  const topExpense = data.topExpenses[0]
  if (topExpense) insights.push({ key: 'top', tone: 'neutral', text: `Maior gasto: ${topExpense.description} (${formatCurrency(topExpense.total)} no período).` })

  return (
    <div className={`grid grid-cols-1 gap-4 sm:gap-5 ${single ? '' : 'lg:grid-cols-2'}`}>
      <Panel title="Resumo">
        <InsightList items={insights} />
      </Panel>
      {!single && (
        <Panel title="Mês a mês" description="Do mais recente para o mais antigo.">
          <ul className="divide-y divide-slate-100">
            {visible.map((m) => (
              <li key={`${m.year}-${m.month}`} className="py-2.5 first:pt-0">
                <div className="flex items-baseline justify-between gap-3">
                  <span className="text-sm font-medium text-slate-900">{monthLabel(m.year, m.month)}</span>
                  <span className={`shrink-0 text-sm font-semibold tabular-nums ${m.balance < 0 ? 'text-red-700' : 'text-emerald-700'}`}>{formatCurrency(m.balance)}</span>
                </div>
                <p className="mt-0.5 text-xs text-slate-500 tabular-nums">
                  entrou {formatCurrency(m.income)} · saiu {formatCurrency(m.expense)}
                </p>
              </li>
            ))}
          </ul>
          {months.length > VISIBLE_MONTHS && (
            <button onClick={() => setShowAll((v) => !v)} className="mt-auto flex min-h-11 items-center text-sm font-medium text-brand-700 hover:underline">
              {showAll ? 'Mostrar menos' : `Ver todos (${months.length})`}
            </button>
          )}
        </Panel>
      )}
    </div>
  )
}
