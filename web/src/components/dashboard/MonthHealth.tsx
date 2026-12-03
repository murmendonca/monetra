import { Link } from 'react-router-dom'
import { ChevronRightIcon } from '@/components/ui/icons'
import { useDashboard } from '@/hooks/useDashboard'
import { useMonth } from '@/hooks/useMonth'
import { formatCurrency, monthLabel, shiftMonth } from '@/lib/format'
import { InsightList, StatusBanner, ValueRow, type Insight } from './Insights'
import { Panel } from './Panel'

/** Abaixo dessa diferença, o gasto do mês conta como "igual à média". */
const SAME_AS_AVERAGE = 0.05
const HISTORY_MONTHS = 6

/** "Como estou neste mês?": um veredito, quanto entra, sai e sobra, e se as contas estão sendo pagas em dia. */
export function MonthHealth({ workspaceId, year, month }: { workspaceId: number; year: number; month: number }) {
  const { data: view, isLoading } = useMonth(workspaceId, year, month)
  const from = shiftMonth(year, month, -HISTORY_MONTHS)
  const to = shiftMonth(year, month, -1)
  const history = useDashboard(workspaceId, { fromYear: from.year, fromMonth: from.month, toYear: to.year, toMonth: to.month })

  const link = `/mes/${year}/${month}`
  const seeMonth = (
    <Link to={link} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold text-brand-700 hover:bg-brand-50">
      Ver mês <ChevronRightIcon className="size-4" />
    </Link>
  )

  if (isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />

  const detail = view?.detail
  if (!detail) {
    return (
      <Panel title={`Como está ${monthLabel(year, month).split(' ')[0].toLowerCase()}`} description="Mês atual" actions={seeMonth}>
        <p className="text-sm text-slate-500">Este mês ainda não foi aberto. Abra para os fixos e parcelas entrarem.</p>
      </Panel>
    )
  }

  const { summary } = detail
  const toPay = summary.pendingExpense + summary.overdueExpense
  const paidShare = summary.totalExpense > 0 ? summary.paidExpense / summary.totalExpense : 0

  const status =
    summary.overdueCount > 0
      ? {
          tone: 'danger' as const,
          title: summary.overdueCount === 1 ? '1 conta atrasada' : `${summary.overdueCount} contas atrasadas`,
          text: `${formatCurrency(summary.overdueExpense)} já venceu. Vale pagar logo para evitar juros e multa.`,
        }
      : summary.balance < 0
        ? { tone: 'warning' as const, title: 'Gastos maiores que as entradas', text: `Faltam ${formatCurrency(-summary.balance)} para fechar o mês no azul.` }
        : toPay === 0 && summary.totalExpense > 0
          ? { tone: 'success' as const, title: 'Tudo pago', text: `As contas do mês estão quitadas. Sobra prevista de ${formatCurrency(summary.balance)}.` }
          : { tone: 'success' as const, title: 'Tudo em dia', text: `Nenhuma conta atrasada. Sobra prevista de ${formatCurrency(summary.balance)}.` }

  const insights: Insight[] = []

  // Pontualidade: das contas já pagas que têm vencimento, quantas foram pagas até o dia.
  const paid = detail.entries.filter((e) => e.kind === 'Expense' && e.status === 'Paid' && e.dueDate && e.paidOn)
  if (paid.length > 0) {
    const late = paid.filter((e) => e.paidOn! > e.dueDate!).length
    insights.push({
      key: 'on-time',
      tone: late === 0 ? 'success' : 'warning',
      text:
        late === 0
          ? `${paid.length === 1 ? 'A conta paga foi paga' : `As ${paid.length} contas pagas foram pagas`} em dia.`
          : `${paid.length - late} de ${paid.length} contas pagas em dia; ${late === 1 ? '1 foi paga' : `${late} foram pagas`} depois do vencimento.`,
    })
  }

  // Comparação com a média dos meses anteriores que têm lançamentos.
  const previous = history.data?.months.filter((m) => m.hasData && m.expense > 0) ?? []
  if (previous.length > 0) {
    const average = previous.reduce((s, m) => s + m.expense, 0) / previous.length
    const diff = (summary.totalExpense - average) / average
    const base = `média de ${formatCurrency(average)} ${previous.length === 1 ? 'do mês anterior' : `dos últimos ${previous.length} meses`}`
    insights.push(
      Math.abs(diff) < SAME_AS_AVERAGE
        ? { key: 'average', tone: 'neutral', text: `Gastos no mesmo nível da ${base}.` }
        : {
            key: 'average',
            tone: diff > 0 ? 'warning' : 'success',
            text: (
              <>
                Gastos{' '}
                <strong className="font-semibold">
                  {Math.round(Math.abs(diff) * 100)}% {diff > 0 ? 'acima' : 'abaixo'}
                </strong>{' '}
                da {base}.
              </>
            ),
          },
    )
  }

  const toReceive = summary.totalIncome - summary.receivedIncome
  if (toReceive > 0) insights.push({ key: 'income', tone: 'neutral', text: `${formatCurrency(toReceive)} de entradas ainda a receber.` })

  return (
    <Panel title={`Como está ${monthLabel(year, month).split(' ')[0].toLowerCase()}`} description="Mês atual" actions={seeMonth}>
      <StatusBanner tone={status.tone} title={status.title}>
        {status.text}
      </StatusBanner>

      <dl className="mt-3 divide-y divide-slate-100">
        <ValueRow label="Entradas" value={formatCurrency(summary.totalIncome)} />
        <ValueRow label="Gastos" value={formatCurrency(summary.totalExpense)} />
        <ValueRow label="Sobra prevista" value={formatCurrency(summary.balance)} strong tone={summary.balance < 0 ? 'negative' : 'positive'} />
      </dl>

      {summary.totalExpense > 0 && (
        <div className="mt-2">
          <div className="flex items-baseline justify-between gap-3 text-xs text-slate-500">
            <span>
              Pago <strong className="font-semibold text-slate-700 tabular-nums">{formatCurrency(summary.paidExpense)}</strong> de{' '}
              <span className="tabular-nums">{formatCurrency(summary.totalExpense)}</span>
            </span>
            <span className="tabular-nums">{Math.round(paidShare * 100)}%</span>
          </div>
          <div className="mt-1.5 flex h-2 overflow-hidden rounded-full bg-slate-100" aria-hidden>
            <div className="bg-emerald-500" style={{ width: `${paidShare * 100}%` }} />
            {summary.overdueExpense > 0 && <div className="bg-red-500" style={{ width: `${(summary.overdueExpense / summary.totalExpense) * 100}%` }} />}
          </div>
        </div>
      )}

      {insights.length > 0 && (
        <div className="mt-5 border-t border-slate-100 pt-4">
          <InsightList items={insights} />
        </div>
      )}
    </Panel>
  )
}
