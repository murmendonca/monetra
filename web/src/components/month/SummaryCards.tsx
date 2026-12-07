import type { ReactNode } from 'react'
import { formatCurrency } from '@/lib/format'
import type { MonthSummary } from '@/models/month'

const pct = (value: number, total: number) => (total > 0 ? Math.min(100, (value / total) * 100) : 0)

/** Barra do quanto já foi pago (ou recebido), com o percentual ao lado: no celular o texto de baixo ocupa a largura toda. */
function Track({ done, overdue = 0, total, label }: { done: number; overdue?: number; total: number; label: string }) {
  return (
    <div className="mt-2 flex items-center gap-2">
      <div className="flex h-1.5 min-w-0 flex-1 overflow-hidden rounded-full bg-slate-100" role="img" aria-label={label}>
        <div className="bg-emerald-500 transition-[width] duration-500 ease-out" style={{ width: `${pct(done, total)}%` }} />
        {overdue > 0 && <div className="bg-red-500" style={{ width: `${pct(overdue, total)}%` }} />}
      </div>
      {total > 0 && (
        <span aria-hidden="true" className="shrink-0 text-xs font-semibold text-slate-600 tabular-nums">
          {Math.round(pct(done, total))}%
        </span>
      )}
    </div>
  )
}

function Kpi({ label, value, valueClass = 'text-slate-900', children }: { label: string; value: number; valueClass?: string; children?: ReactNode }) {
  return (
    <div className="min-w-0 p-3.5 sm:p-4">
      <dt className="text-xs font-medium text-slate-500 sm:text-[13px]">{label}</dt>
      <dd className={`mt-0.5 text-lg font-bold tracking-tight whitespace-nowrap tabular-nums sm:text-2xl ${valueClass}`}>{formatCurrency(value)}</dd>
      {children}
    </div>
  )
}

/** Embaixo da barra: quanto já foi pago (ou recebido). */
function Progress({ total, value, verb }: { total: number; value: number; verb: string }) {
  if (total === 0) return <p className="mt-1 text-xs text-slate-500">nada lançado</p>
  if (value >= total) return <p className="mt-1 text-xs font-semibold text-emerald-700">tudo {verb}</p>
  return (
    <p className="mt-1 text-xs text-slate-500 tabular-nums">
      <span className={value > 0 ? 'font-semibold text-emerald-700' : ''}>{formatCurrency(value)}</span> já {verb}
    </p>
  )
}

/** Faixa de 4 indicadores: entradas, saídas, saldo previsto e quanto falta pagar (com o quanto já foi pago). */
export function SummaryCards({ summary }: { summary: MonthSummary }) {
  const toPay = Math.max(0, summary.totalExpense - summary.paidExpense)

  return (
    <section aria-label="Resumo do mês" className="overflow-hidden rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
      <dl className="grid grid-cols-2 divide-slate-100 lg:grid-cols-4 lg:divide-x [&>*:nth-child(-n+2)]:border-b [&>*:nth-child(-n+2)]:border-slate-100 lg:[&>*:nth-child(-n+2)]:border-b-0 [&>*:nth-child(odd)]:border-r [&>*:nth-child(odd)]:border-slate-100 lg:[&>*:nth-child(odd)]:border-r-0">
        <Kpi label="Entradas" value={summary.totalIncome}>
          <Track done={summary.receivedIncome} total={summary.totalIncome} label={`${formatCurrency(summary.receivedIncome)} recebido de ${formatCurrency(summary.totalIncome)}`} />
          <Progress total={summary.totalIncome} value={summary.receivedIncome} verb="recebido" />
        </Kpi>
        <Kpi label="Saídas" value={summary.totalExpense}>
          <p className="mt-1.5 text-xs text-slate-500">total do mês</p>
        </Kpi>
        <Kpi label="Saldo previsto" value={summary.balance} valueClass={summary.balance < 0 ? 'text-red-700' : 'text-emerald-700'}>
          <p className="mt-1.5 text-xs text-slate-500">entradas menos saídas</p>
        </Kpi>
        <Kpi label="Falta pagar este mês" value={toPay} valueClass={summary.overdueExpense > 0 ? 'text-red-700' : 'text-slate-900'}>
          <Track
            done={summary.paidExpense}
            overdue={summary.overdueExpense}
            total={summary.totalExpense}
            label={`${formatCurrency(summary.paidExpense)} pago de ${formatCurrency(summary.totalExpense)}`}
          />
          <Progress total={summary.totalExpense} value={summary.paidExpense} verb="pago" />
          {summary.overdueExpense > 0 && <p className="mt-0.5 text-xs font-semibold text-red-700">{formatCurrency(summary.overdueExpense)} em atraso</p>}
        </Kpi>
      </dl>
    </section>
  )
}
