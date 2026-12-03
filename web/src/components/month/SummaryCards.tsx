import type { ReactNode } from 'react'
import { formatCurrency } from '@/lib/format'
import type { MonthSummary } from '@/models/month'

const pct = (value: number, total: number) => (total > 0 ? Math.min(100, (value / total) * 100) : 0)

function Track({ done, overdue = 0, total, label }: { done: number; overdue?: number; total: number; label: string }) {
  return (
    <div className="mt-2 flex h-1.5 overflow-hidden rounded-full bg-slate-100" role="img" aria-label={label}>
      <div className="bg-emerald-500 transition-[width] duration-500 ease-out" style={{ width: `${pct(done, total)}%` }} />
      {overdue > 0 && <div className="bg-red-500" style={{ width: `${pct(overdue, total)}%` }} />}
    </div>
  )
}

function Kpi({ label, value, valueClass = 'text-slate-900', highlight, children }: { label: string; value: number; valueClass?: string; highlight?: boolean; children?: ReactNode }) {
  return (
    <div className={`min-w-0 p-3.5 sm:p-4 ${highlight ? 'shadow-[inset_0_3px_0_var(--color-brand-600)]' : ''}`}>
      <dt className="text-xs font-medium text-slate-500 sm:text-[13px]">{label}</dt>
      <dd className={`mt-0.5 text-lg font-bold tracking-tight whitespace-nowrap tabular-nums sm:text-2xl ${valueClass}`}>{formatCurrency(value)}</dd>
      {children}
    </div>
  )
}

/** Faixa de 4 indicadores. "A pagar" fica em destaque: é a pergunta do dia a dia. */
export function SummaryCards({ summary }: { summary: MonthSummary }) {
  const toPay = Math.max(0, summary.totalExpense - summary.paidExpense)
  const paidShare = Math.round(pct(summary.paidExpense, summary.totalExpense))

  return (
    <section aria-label="Resumo do mês" className="overflow-hidden rounded-xl bg-white shadow-sm ring-1 ring-slate-200">
      <dl className="grid grid-cols-2 divide-slate-100 lg:grid-cols-4 lg:divide-x [&>*:nth-child(-n+2)]:border-b [&>*:nth-child(-n+2)]:border-slate-100 lg:[&>*:nth-child(-n+2)]:border-b-0 [&>*:nth-child(odd)]:border-r [&>*:nth-child(odd)]:border-slate-100 lg:[&>*:nth-child(odd)]:border-r-0">
        <Kpi label="A pagar este mês" value={toPay} highlight valueClass={summary.overdueExpense > 0 ? 'text-red-700' : 'text-slate-900'}>
          <p className={`mt-1.5 text-xs ${summary.overdueExpense > 0 ? 'font-semibold text-red-700' : 'text-slate-500'}`}>
            {summary.overdueExpense > 0
              ? `${formatCurrency(summary.overdueExpense)} atrasado${summary.overdueCount > 1 ? ` (${summary.overdueCount})` : ''}`
              : toPay === 0 && summary.totalExpense > 0
                ? 'tudo pago'
                : 'nada atrasado'}
          </p>
        </Kpi>
        <Kpi label="Saldo previsto" value={summary.balance} valueClass={summary.balance < 0 ? 'text-red-700' : 'text-emerald-700'}>
          <p className="mt-1.5 text-xs text-slate-500">entradas menos saídas</p>
        </Kpi>
        <Kpi label="Entradas" value={summary.totalIncome}>
          <Track done={summary.receivedIncome} total={summary.totalIncome} label={`${formatCurrency(summary.receivedIncome)} recebido de ${formatCurrency(summary.totalIncome)}`} />
          <p className="mt-1 text-xs text-slate-500">
            {summary.totalIncome === 0 ? 'nada lançado' : `${formatCurrency(summary.receivedIncome)} recebido`}
          </p>
        </Kpi>
        <Kpi label="Saídas" value={summary.totalExpense}>
          <Track
            done={summary.paidExpense}
            overdue={summary.overdueExpense}
            total={summary.totalExpense}
            label={`${formatCurrency(summary.paidExpense)} pago de ${formatCurrency(summary.totalExpense)}`}
          />
          <p className="mt-1 text-xs text-slate-500">{summary.totalExpense === 0 ? 'nada lançado' : `${paidShare}% pago`}</p>
        </Kpi>
      </dl>
    </section>
  )
}
