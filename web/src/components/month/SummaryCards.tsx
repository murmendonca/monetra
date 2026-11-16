import { formatCurrency } from '@/lib/format'
import type { MonthSummary } from '@/models/month'

function Figure({
  label,
  value,
  tone = 'default',
  className = '',
}: {
  label: string
  value: number
  tone?: 'default' | 'positive' | 'negative'
  className?: string
}) {
  const color = tone === 'positive' ? 'text-emerald-700' : tone === 'negative' ? 'text-red-700' : 'text-slate-900'
  return (
    <div className={`min-w-0 ${className}`}>
      <dt className="text-xs text-slate-500 sm:text-sm">{label}</dt>
      <dd className={`mt-0.5 text-base font-bold tracking-tight tabular-nums sm:text-2xl ${color}`}>{formatCurrency(value)}</dd>
    </div>
  )
}

/** Barra de progresso com o que já foi quitado; o trecho atrasado aparece em vermelho. */
function Progress({
  label,
  done,
  overdue = 0,
  total,
  doneLabel,
  restLabel,
}: {
  label: string
  done: number
  overdue?: number
  total: number
  doneLabel: string
  restLabel: string
}) {
  const pct = (value: number) => (total > 0 ? Math.min(100, (value / total) * 100) : 0)
  const rest = Math.max(0, total - done)
  const finished = total > 0 && rest === 0

  return (
    <div>
      <div className="flex items-baseline justify-between gap-3 text-xs sm:text-sm">
        <span className="shrink-0 font-medium text-slate-700">{label}</span>
        <span className="min-w-0 text-right tabular-nums text-slate-500">
          {total === 0 ? (
            'nada lançado'
          ) : finished ? (
            <span className="font-medium text-emerald-700">tudo {doneLabel}</span>
          ) : (
            <>
              <span className="hidden sm:inline">
                {formatCurrency(done)} {doneLabel} ·{' '}
              </span>
              <span className="font-medium text-slate-700">
                {formatCurrency(rest)} {restLabel}
              </span>
            </>
          )}
        </span>
      </div>
      <div
        className="mt-1.5 flex h-2 overflow-hidden rounded-full bg-slate-100"
        role="img"
        aria-label={`${label}: ${formatCurrency(done)} ${doneLabel} de ${formatCurrency(total)}${overdue > 0 ? `, ${formatCurrency(overdue)} atrasado` : ''}`}
      >
        <div className="bg-emerald-500 transition-[width] duration-500 ease-out" style={{ width: `${pct(done)}%` }} />
        {overdue > 0 && <div className="bg-red-500" style={{ width: `${pct(overdue)}%` }} />}
      </div>
    </div>
  )
}

export function SummaryCards({ summary }: { summary: MonthSummary }) {
  return (
    <section aria-label="Resumo do mês" className="rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      {/* No celular o saldo vai para a primeira linha, inteiro; nas telas largas os três ficam lado a lado. */}
      <dl className="grid grid-cols-2 gap-x-4 gap-y-3 sm:grid-cols-3 sm:gap-6">
        <Figure label="Saldo" value={summary.balance} tone={summary.balance < 0 ? 'negative' : 'positive'} className="col-span-2 sm:order-last sm:col-span-1" />
        <Figure label="Entradas" value={summary.totalIncome} />
        <Figure label="Gastos" value={summary.totalExpense} />
      </dl>

      <div className="mt-4 grid gap-3 border-t border-slate-100 pt-4 sm:grid-cols-2 sm:gap-6">
        <Progress
          label="Gastos"
          done={summary.paidExpense}
          overdue={summary.overdueExpense}
          total={summary.totalExpense}
          doneLabel="pago"
          restLabel="a pagar"
        />
        <Progress label="Entradas" done={summary.receivedIncome} total={summary.totalIncome} doneLabel="recebido" restLabel="a receber" />
      </div>

      {summary.overdueCount > 0 && (
        <p className="mt-3 text-xs font-medium text-red-700 sm:text-sm">
          {summary.overdueCount === 1 ? '1 conta atrasada' : `${summary.overdueCount} contas atrasadas`} · {formatCurrency(summary.overdueExpense)}
        </p>
      )}
    </section>
  )
}
