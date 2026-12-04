import { Link } from 'react-router-dom'
import { ChevronRightIcon } from '@/components/ui/icons'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useMonth } from '@/hooks/useMonth'
import { useRecurrences } from '@/hooks/useTemplates'
import { daysBetween, formatCurrency, formatDayMonth, monthLabel, shiftMonth, todayIso } from '@/lib/format'
import type { Entry } from '@/models/month'
import type { Recurrence } from '@/models/templates'
import { StatusBanner, ValueRow } from './Insights'
import { Panel } from './Panel'

const LIST_LIMIT = 5
const WEEK = 7

/** "Como está minha previsão de pagamentos?": o que já venceu, o que vence na semana, o resto do mês e o mês seguinte. */
export function PaymentForecast({ workspaceId, year, month }: { workspaceId: number; year: number; month: number }) {
  const today = todayIso()
  const next = shiftMonth(year, month, 1)
  const current = useMonth(workspaceId, year, month)
  const nextMonth = useMonth(workspaceId, next.year, next.month)
  const recurrences = useRecurrences(workspaceId)
  const outlook = useInstallmentOutlook(workspaceId)

  if (current.isLoading) return <div className="h-full min-h-64 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />

  const open = (current.data?.detail?.entries ?? [])
    .filter((e) => e.kind === 'Expense' && e.status !== 'Paid')
    .sort((a, b) => rank(a) - rank(b) || (a.dueDate ?? '9').localeCompare(b.dueDate ?? '9'))
  const overdue = open.filter((e) => e.status === 'Overdue')
  const week = open.filter((e) => e.status !== 'Overdue' && e.dueDate && daysBetween(today, e.dueDate) <= WEEK)
  const later = open.filter((e) => !overdue.includes(e) && !week.includes(e))
  const sum = (list: Entry[]) => list.reduce((s, e) => s + e.amount, 0)
  const count = (n: number) => (n === 1 ? '1 conta' : `${n} contas`)

  // Mês seguinte: se já foi aberto, os números reais; senão, uma estimativa com fixos e parcelas já cadastrados.
  const nextDetail = nextMonth.data?.detail
  const activeIn = (r: Recurrence) =>
    r.active && ym(r.startYear, r.startMonth) <= ym(next.year, next.month) && (!r.endYear || !r.endMonth || ym(r.endYear, r.endMonth) >= ym(next.year, next.month))
  const fixedExpense = (recurrences.data ?? []).filter((r) => r.kind === 'Expense' && activeIn(r)).reduce((s, r) => s + r.amount, 0)
  const fixedIncome = (recurrences.data ?? []).filter((r) => r.kind === 'Income' && activeIn(r)).reduce((s, r) => s + r.amount, 0)
  const installments = outlook.data?.months.find((m) => m.year === next.year && m.month === next.month)?.amount ?? 0
  const nextExpense = nextDetail ? nextDetail.summary.totalExpense : fixedExpense + installments
  const nextIncome = nextDetail ? nextDetail.summary.totalIncome : fixedIncome

  return (
    <Panel
      title="Próximos pagamentos"
      description="O que ainda vai sair"
      actions={
        <Link to={`/mes/${year}/${month}`} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold whitespace-nowrap text-brand-700 hover:bg-brand-50">
          Pagar <ChevronRightIcon className="size-4" />
        </Link>
      }
    >
      {open.length === 0 ? (
        <StatusBanner tone="success" title="Nada a pagar neste mês">
          Todas as contas de {monthLabel(year, month).split(' ')[0].toLowerCase()} estão pagas.
        </StatusBanner>
      ) : (
        <>
          <dl className="divide-y divide-slate-100">
            {overdue.length > 0 && (
              <div className="flex items-baseline justify-between gap-3 py-2">
                <dt className="text-sm font-medium text-red-700">
                  Atrasadas <span className="font-normal text-red-600/80">· {count(overdue.length)}</span>
                </dt>
                <dd className="shrink-0 text-sm font-semibold tabular-nums text-red-700">{formatCurrency(sum(overdue))}</dd>
              </div>
            )}
            {(week.length > 0 || overdue.length === 0) && <ValueRow label={`Próximos ${WEEK} dias · ${count(week.length)}`} value={formatCurrency(sum(week))} />}
            {later.length > 0 && <ValueRow label={`Até o fim do mês · ${count(later.length)}`} value={formatCurrency(sum(later))} />}
          </dl>

          <ul className="mt-3 divide-y divide-slate-100 border-t border-slate-100">
            {open.slice(0, LIST_LIMIT).map((entry) => {
              const when = dueLabel(entry, today)
              return (
                <li key={entry.id} className="flex items-center gap-3 py-2.5">
                  <span className="min-w-0 flex-1">
                    <span className="block truncate text-sm text-slate-900">{entry.description}</span>
                    <span className={`block text-xs ${entry.status === 'Overdue' ? 'font-medium text-red-700' : when.soon ? 'font-medium text-amber-700' : 'text-slate-500'}`}>
                      {when.text}
                    </span>
                  </span>
                  <span className="shrink-0 text-sm font-semibold tabular-nums text-slate-900">{formatCurrency(entry.amount)}</span>
                </li>
              )
            })}
          </ul>
          {open.length > LIST_LIMIT && (
            <Link to={`/mes/${year}/${month}`} className="flex min-h-11 items-center text-sm font-medium text-brand-700 hover:underline">
              e mais {open.length - LIST_LIMIT} em aberto
            </Link>
          )}
        </>
      )}

      <div className="mt-auto pt-5">
        <div className="rounded-lg bg-slate-50 px-3.5 py-3">
          <h3 className="text-sm font-semibold text-slate-900">Previsão para {monthLabel(next.year, next.month).toLowerCase()}</h3>
          <dl className="mt-1 divide-y divide-slate-200/70">
            <ValueRow
              label="Gastos previstos"
              value={formatCurrency(nextExpense)}
              hint={nextDetail ? 'mês já aberto' : estimateHint(fixedExpense, installments)}
            />
            {nextIncome > 0 && <ValueRow label="Entradas previstas" value={formatCurrency(nextIncome)} />}
            {nextIncome > 0 && <ValueRow label="Sobra prevista" value={formatCurrency(nextIncome - nextExpense)} tone={nextIncome - nextExpense < 0 ? 'negative' : 'positive'} />}
          </dl>
          {!nextDetail && <p className="mt-1 text-xs text-slate-500">Gastos avulsos e faturas de cartão entram quando forem lançados.</p>}
        </div>
      </div>
    </Panel>
  )
}

const ym = (year: number, month: number) => year * 12 + month

/** De onde vem a estimativa, sem listar parte zerada ("fixos R$ 0,00 + ..."). */
function estimateHint(fixed: number, installments: number) {
  if (fixed > 0 && installments > 0) return `fixos ${formatCurrency(fixed)} + parcelas ${formatCurrency(installments)}`
  if (installments > 0) return 'só parcelas cadastradas'
  if (fixed > 0) return 'só fixos cadastrados'
  return 'nenhum fixo ou parcela cadastrado'
}

function rank(entry: Entry) {
  return entry.status === 'Overdue' ? 0 : 1
}

/** "atrasada há 3 dias", "vence hoje", "vence amanhã", "vence em 5 dias", "vence 28/12". */
function dueLabel(entry: Entry, today: string): { text: string; soon: boolean } {
  if (!entry.dueDate) return { text: 'sem vencimento', soon: false }
  const days = daysBetween(today, entry.dueDate)
  if (entry.status === 'Overdue' || days < 0) return { text: days === -1 ? 'atrasada desde ontem' : `atrasada há ${-days} dias`, soon: false }
  if (days === 0) return { text: 'vence hoje', soon: true }
  if (days === 1) return { text: 'vence amanhã', soon: true }
  if (days <= WEEK) return { text: `vence em ${days} dias`, soon: false }
  return { text: `vence ${formatDayMonth(entry.dueDate)}`, soon: false }
}
