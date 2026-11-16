import { formatCurrency } from '@/lib/format'
import type { MonthSummary } from '@/models/month'

function Stat({ label, value, detail, tone = 'default' }: { label: string; value: number; detail?: string; tone?: 'default' | 'positive' | 'negative' }) {
  const color = tone === 'positive' ? 'text-emerald-700' : tone === 'negative' ? 'text-red-700' : 'text-slate-900'
  return (
    <div className="min-w-0 rounded-xl bg-white p-3 shadow-sm ring-1 ring-slate-200 sm:p-4">
      <p className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</p>
      <p className={`mt-1 text-base font-bold tabular-nums min-[380px]:text-lg sm:text-xl ${color}`}>{formatCurrency(value)}</p>
      {detail && <p className="mt-0.5 text-xs text-slate-500">{detail}</p>}
    </div>
  )
}

export function SummaryCards({ summary }: { summary: MonthSummary }) {
  return (
    <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
      <Stat label="Entradas" value={summary.totalIncome} detail={`${formatCurrency(summary.receivedIncome)} recebido`} />
      <Stat label="Gastos" value={summary.totalExpense} detail={`${formatCurrency(summary.paidExpense)} pago`} />
      <Stat label="Saldo" value={summary.balance} tone={summary.balance < 0 ? 'negative' : 'positive'} detail="entradas − gastos" />
      <Stat
        label="A pagar"
        value={summary.pendingExpense + summary.overdueExpense}
        tone={summary.overdueCount > 0 ? 'negative' : 'default'}
        detail={summary.overdueCount > 0 ? `${formatCurrency(summary.overdueExpense)} atrasado` : 'nada atrasado'}
      />
    </div>
  )
}
