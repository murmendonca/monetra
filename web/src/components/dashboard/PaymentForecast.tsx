import { Link } from 'react-router-dom'
import { ChevronRightIcon } from '@/components/ui/icons'
import { useInstallmentOutlook } from '@/hooks/useDashboard'
import { useMonth } from '@/hooks/useMonth'
import { useRecurrences } from '@/hooks/useTemplates'
import { daysBetween, formatCurrency, formatDayMonth, monthLabel, shiftMonth, todayIso } from '@/lib/format'
import type { Entry } from '@/models/month'
import type { Recurrence } from '@/models/templates'
import { ValueRow } from './Insights'
import { Panel, Tag } from './Panel'

const LIST_LIMIT = 5
const WEEK = 7

/** O que falta pagar no mês (atrasado, semana, resto do mês) numa barra, os próximos da fila e a previsão do mês seguinte. */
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

  // Mês seguinte: se já foi aberto, os números reais; senão, uma estimativa com fixos e parcelas já cadastrados.
  const nextDetail = nextMonth.data?.detail
  const activeIn = (r: Recurrence) =>
    r.active && ym(r.startYear, r.startMonth) <= ym(next.year, next.month) && (!r.endYear || !r.endMonth || ym(r.endYear, r.endMonth) >= ym(next.year, next.month))
  const fixedExpense = (recurrences.data ?? []).filter((r) => r.kind === 'Expense' && activeIn(r)).reduce((s, r) => s + r.amount, 0)
  const fixedIncome = (recurrences.data ?? []).filter((r) => r.kind === 'Income' && activeIn(r)).reduce((s, r) => s + r.amount, 0)
  const installments = outlook.data?.months.find((m) => m.year === next.year && m.month === next.month)?.amount ?? 0
  const nextExpense = nextDetail ? nextDetail.summary.totalExpense : fixedExpense + installments
  const nextIncome = nextDetail ? nextDetail.summary.totalIncome : fixedIncome

  const totalOpen = sum(open)
  const buckets = [
    { key: 'overdue', label: 'Atrasadas', items: overdue, swatch: 'bg-red-500' },
    { key: 'week', label: `Próximos ${WEEK} dias`, items: week, swatch: 'bg-amber-400' },
    { key: 'later', label: 'Até o fim do mês', items: later, swatch: 'bg-slate-300' },
  ].filter((b) => b.items.length > 0)
  const nextBalance = nextIncome - nextExpense

  return (
    <Panel
      title="A pagar"
      meta={open.length > 0 ? <Tag>{formatCurrency(totalOpen)}</Tag> : <Tag tone="good">nada em aberto</Tag>}
      actions={
        <Link to={`/mes/${year}/${month}`} className="flex min-h-11 items-center gap-0.5 rounded-lg px-2 text-sm font-semibold whitespace-nowrap text-brand-700 hover:bg-brand-50">
          Pagar <ChevronRightIcon className="size-4" />
        </Link>
      }
    >
      {open.length > 0 && (
        <>
          {/* Quanto do que falta já venceu, vence na semana ou fica para depois: uma barra só, com 2px entre as partes. */}
          <div className="flex h-2.5 gap-0.5 overflow-hidden rounded-full" role="img" aria-label={buckets.map((b) => `${b.label}: ${formatCurrency(sum(b.items))}`).join(', ')}>
            {buckets.map((b) => (
              <span
                key={b.key}
                className={`h-full origin-left animate-grow first:rounded-l-full last:rounded-r-full ${b.swatch}`}
                style={{ width: `${(sum(b.items) / totalOpen) * 100}%` }}
              />
            ))}
          </div>
          <dl className="mt-2 divide-y divide-slate-100">
            {buckets.map((b) => (
              <ValueRow
                key={b.key}
                label={`${b.label} · ${b.items.length}`}
                value={formatCurrency(sum(b.items))}
                swatch={b.swatch}
                tone={b.key === 'overdue' ? 'negative' : undefined}
              />
            ))}
          </dl>

          <ul className="mt-2 divide-y divide-slate-100 border-t border-slate-100">
            {open.slice(0, LIST_LIMIT).map((entry) => {
              const when = dueLabel(entry, today)
              return (
                <li key={entry.id} className="flex items-center gap-3 py-2">
                  <span className="min-w-0 flex-1 truncate text-sm text-slate-900">{entry.description}</span>
                  <span
                    className={`shrink-0 text-xs tabular-nums ${entry.status === 'Overdue' ? 'font-medium text-red-700' : when.soon ? 'font-medium text-amber-700' : 'text-slate-500'}`}
                  >
                    {when.text}
                  </span>
                  <span className="w-24 shrink-0 text-right text-sm font-semibold text-slate-900 tabular-nums">{formatCurrency(entry.amount)}</span>
                </li>
              )
            })}
          </ul>
          {open.length > LIST_LIMIT && (
            <Link to={`/mes/${year}/${month}`} className="flex min-h-10 items-center text-sm font-medium text-brand-700 hover:underline">
              +{open.length - LIST_LIMIT} em aberto
            </Link>
          )}
        </>
      )}

      <div className="mt-auto pt-4">
        <div className="rounded-lg bg-slate-50 p-3">
          <div className="flex items-center justify-between gap-2">
            <h3 className="text-xs font-semibold text-slate-700">{monthLabel(next.year, next.month)}</h3>
            {!nextDetail && <Tag title={`Estimativa com ${estimateHint(fixedExpense, installments)}. Gastos avulsos e faturas entram quando forem lançados.`}>previsão</Tag>}
          </div>
          <dl className="mt-1 divide-y divide-slate-200/70">
            <ValueRow label="Gastos" value={formatCurrency(nextExpense)} />
            {nextIncome > 0 && <ValueRow label="Entradas" value={formatCurrency(nextIncome)} />}
            {nextIncome > 0 && <ValueRow label="Sobra" value={formatCurrency(nextBalance)} tone={nextBalance < 0 ? 'negative' : undefined} strong />}
          </dl>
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

/** Curto, para caber na linha: "venceu há 3 dias", "hoje", "amanhã", "em 5 dias", "28/12". */
function dueLabel(entry: Entry, today: string): { text: string; soon: boolean } {
  if (!entry.dueDate) return { text: '—', soon: false }
  const days = daysBetween(today, entry.dueDate)
  if (entry.status === 'Overdue' || days < 0) return { text: days === -1 ? 'venceu ontem' : `venceu há ${-days} dias`, soon: false }
  if (days === 0) return { text: 'hoje', soon: true }
  if (days === 1) return { text: 'amanhã', soon: true }
  if (days <= WEEK) return { text: `em ${days} dias`, soon: false }
  return { text: formatDayMonth(entry.dueDate), soon: false }
}
