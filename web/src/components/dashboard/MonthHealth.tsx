import { Link } from 'react-router-dom'
import { ChevronRightIcon } from '@/components/ui/icons'
import { useDashboard } from '@/hooks/useDashboard'
import { useMonth } from '@/hooks/useMonth'
import { formatCurrency, monthLabel, shiftMonth } from '@/lib/format'
import { Meter, MiniStat } from './Insights'
import { Panel, Tag } from './Panel'

/** Abaixo dessa diferença, o gasto do mês conta como "igual à média". */
const SAME_AS_AVERAGE = 0.05
const HISTORY_MONTHS = 6

/** O mês atual em números: o veredito numa etiqueta, a sobra, entradas contra gastos e quanto já foi pago. */
export function MonthHealth({ workspaceId, year, month }: { workspaceId: number; year: number; month: number }) {
  const { data: view, isLoading } = useMonth(workspaceId, year, month)
  const from = shiftMonth(year, month, -HISTORY_MONTHS)
  const to = shiftMonth(year, month, -1)
  const history = useDashboard(workspaceId, { fromYear: from.year, fromMonth: from.month, toYear: to.year, toMonth: to.month })
  const name = monthLabel(year, month).split(' ')[0]

  const seeMonth = (
    <Link to={`/mes/${year}/${month}`} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold text-brand-700 hover:bg-brand-50">
      Ver mês <ChevronRightIcon className="size-4" />
    </Link>
  )

  if (isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />

  const detail = view?.detail
  if (!detail) {
    return (
      <Panel title={name} actions={seeMonth}>
        <p className="text-sm text-slate-500">Mês ainda não aberto.</p>
      </Panel>
    )
  }

  const { summary } = detail
  const toPay = summary.pendingExpense + summary.overdueExpense
  const status =
    summary.overdueCount > 0 ? (
      <Tag tone="bad">{summary.overdueCount === 1 ? '1 atrasada' : `${summary.overdueCount} atrasadas`}</Tag>
    ) : summary.balance < 0 ? (
      <Tag tone="warn">no vermelho</Tag>
    ) : toPay === 0 && summary.totalExpense > 0 ? (
      <Tag tone="good">tudo pago</Tag>
    ) : (
      <Tag tone="good">em dia</Tag>
    )

  // Pontualidade: das contas pagas com vencimento, quantas foram pagas até o dia.
  const paid = detail.entries.filter((e) => e.kind === 'Expense' && e.status === 'Paid' && e.dueDate && e.paidOn)
  const onTime = paid.filter((e) => e.paidOn! <= e.dueDate!).length

  // Gastos contra a média dos meses anteriores com lançamentos.
  const previous = history.data?.months.filter((m) => m.hasData && m.expense > 0) ?? []
  const average = previous.length > 0 ? previous.reduce((s, m) => s + m.expense, 0) / previous.length : null
  const diff = average ? (summary.totalExpense - average) / average : null

  const toReceive = summary.totalIncome - summary.receivedIncome
  const scale = Math.max(summary.totalIncome, summary.totalExpense)
  const paidShare = summary.totalExpense > 0 ? summary.paidExpense / summary.totalExpense : 0

  return (
    <Panel title={name} meta={status} actions={seeMonth}>
      <dl>
        <dt className="text-xs font-medium text-slate-500">Sobra prevista</dt>
        <dd className={`mt-0.5 text-3xl font-semibold tracking-tight tabular-nums ${summary.balance < 0 ? 'text-red-700' : 'text-slate-900'}`}>
          {formatCurrency(summary.balance)}
        </dd>
      </dl>

      <dl className="mt-4 space-y-3">
        <div>
          <div className="flex items-baseline justify-between text-sm">
            <dt className="text-slate-600">Entradas</dt>
            <dd className="font-semibold text-slate-900 tabular-nums">{formatCurrency(summary.totalIncome)}</dd>
          </div>
          <div className="mt-1.5">
            <Meter value={summary.totalIncome} max={scale} color="var(--color-brand-600)" />
          </div>
        </div>
        <div>
          <div className="flex items-baseline justify-between text-sm">
            <dt className="text-slate-600">Gastos</dt>
            <dd className="font-semibold text-slate-900 tabular-nums">{formatCurrency(summary.totalExpense)}</dd>
          </div>
          <div className="mt-1.5">
            <Meter value={summary.totalExpense} max={scale} color="var(--color-viz-expense)" />
          </div>
        </div>
      </dl>

      {summary.totalExpense > 0 && (
        <div className="mt-5">
          <div className="flex items-baseline justify-between text-xs text-slate-500">
            <span>Pagamento dos gastos</span>
            <span className="tabular-nums">
              <span className="font-semibold text-slate-700">{formatCurrency(summary.paidExpense)}</span> pago
            </span>
          </div>
          {/* Pago, atrasado e o resto, numa barra só com 2px entre as partes. */}
          <div className="mt-1.5 flex h-2 gap-0.5 overflow-hidden rounded-full bg-slate-100" aria-hidden="true">
            <span className="h-full origin-left animate-grow rounded-l-full bg-brand-600" style={{ width: `${paidShare * 100}%` }} />
            {summary.overdueExpense > 0 && (
              <span className="h-full origin-left animate-grow bg-red-500" style={{ width: `${(summary.overdueExpense / summary.totalExpense) * 100}%` }} />
            )}
          </div>
        </div>
      )}

      <dl className="mt-5 grid grid-cols-3 gap-2">
        <MiniStat label="Pago" value={`${Math.round(paidShare * 100)}%`} tone={paidShare >= 1 ? 'good' : undefined} />
        {paid.length > 0 ? (
          <MiniStat label="Pagas em dia" value={`${onTime}/${paid.length}`} tone={onTime === paid.length ? 'good' : 'warn'} />
        ) : (
          <MiniStat label="Pagas em dia" value="—" />
        )}
        {diff !== null && Math.abs(diff) >= SAME_AS_AVERAGE ? (
          <MiniStat label={`vs média ${previous.length}m`} value={`${diff > 0 ? '+' : '−'}${Math.round(Math.abs(diff) * 100)}%`} tone={diff > 0 ? 'bad' : 'good'} />
        ) : diff !== null ? (
          <MiniStat label={`vs média ${previous.length}m`} value="na média" />
        ) : (
          <MiniStat label="A receber" value={formatCurrency(toReceive)} />
        )}
      </dl>
      {toReceive > 0 && diff !== null && <p className="mt-2 text-xs text-slate-500 tabular-nums">{formatCurrency(toReceive)} a receber</p>}
    </Panel>
  )
}
