import type { ReactNode } from 'react'
import { PiggyIcon } from '@/components/ui/icons'
import { formatCurrency } from '@/lib/format'
import type { MonthSummary } from '@/models/month'

const pct = (value: number, total: number) => (total > 0 ? Math.min(100, (value / total) * 100) : 0)

type Tone = 'plain' | 'good' | 'bad'

/** Ao passar o mouse o bloco sobe um pouco e ganha sombra. Cada indicador é um bloco próprio, como os grupos da lista: o saldo ganha o mesmo fundo verde (ou vermelho) dos cabeçalhos. */
const toneCard: Record<Tone, string> = {
  plain: 'bg-white ring-slate-200/80 hover:ring-slate-300',
  good: 'bg-brand-50 ring-brand-200 hover:ring-brand-300',
  bad: 'bg-red-50 ring-red-200 hover:ring-red-300',
}
const toneLabel: Record<Tone, string> = { plain: 'text-slate-500', good: 'text-brand-800', bad: 'text-red-800' }
const toneValue: Record<Tone, string> = { plain: 'text-slate-900', good: 'text-brand-900', bad: 'text-red-700' }

interface Bar {
  done: number
  overdue?: number
  total: number
  label: string
}

/** Linha fina colada na base do bloco, igual à dos cabeçalhos de grupo: verde o que já foi, vermelho o atrasado. */
function EdgeBar({ done, overdue = 0, total, label }: Bar) {
  return (
    <div className="absolute inset-x-0 bottom-0 flex h-[3px] bg-brand-100" role="img" aria-label={label}>
      <span className="origin-left animate-grow bg-brand-500 transition-[width] duration-700 ease-(--ease-out-expo)" style={{ width: `${pct(done, total)}%` }} />
      {overdue > 0 && <span className="origin-left animate-grow bg-red-400 [animation-delay:120ms]" style={{ width: `${pct(overdue, total)}%` }} />}
    </div>
  )
}

function Kpi({ label, value, tone = 'plain', badge, bar, children }: { label: string; value: number; tone?: Tone; badge?: ReactNode; bar?: Bar; children?: ReactNode }) {
  return (
    <div
      className={`relative flex min-w-0 flex-col overflow-hidden rounded-xl p-3.5 ring-1 transition-[transform,box-shadow] duration-300 ease-(--ease-out-expo) hover:-translate-y-0.5 hover:shadow-[0_8px_20px_-8px_rgb(15_23_42/0.18)] sm:p-4 ${toneCard[tone]} ${bar ? 'pb-4 sm:pb-5' : ''}`}
    >
      <dt className={`flex items-start justify-between gap-2 text-xs font-medium sm:text-[13px] ${toneLabel[tone]}`}>
        <span className="min-w-0">{label}</span>
        {badge}
      </dt>
      <dd className={`mt-1.5 text-lg font-semibold tracking-tight whitespace-nowrap tabular-nums sm:text-2xl ${toneValue[tone]}`}>{formatCurrency(value)}</dd>
      <dd className="mt-1 space-y-0.5 text-xs text-slate-600 tabular-nums">{children}</dd>
      {bar && <EdgeBar {...bar} />}
    </div>
  )
}

/** Percentual no canto do bloco; vira verde quando chega a 100%. */
function Percent({ value, total }: { value: number; total: number }) {
  if (total === 0) return null
  const full = value >= total
  return (
    <span
      aria-hidden="true"
      className={`shrink-0 rounded-full px-1.5 text-[11px] leading-5 font-semibold tabular-nums ${full ? 'bg-brand-100 text-brand-800' : 'bg-slate-100 text-slate-600'}`}
    >
      {Math.round(pct(value, total))}%
    </span>
  )
}

/** Quanto já foi pago (ou recebido). */
function Progress({ total, value, verb }: { total: number; value: number; verb: string }) {
  if (total === 0) return <p>nada lançado</p>
  if (value >= total) return <p className="font-medium text-brand-700">tudo {verb}</p>
  return (
    <p>
      <span className="font-medium text-slate-800">{formatCurrency(value)}</span> já {verb}
    </p>
  )
}

/** Quatro blocos: entradas, saídas, saldo previsto (em destaque) e quanto falta pagar. */
export function SummaryCards({ summary }: { summary: MonthSummary }) {
  const toPay = Math.max(0, summary.totalExpense - summary.paidExpense)
  const spentShare = summary.totalIncome > 0 ? Math.round((summary.totalExpense / summary.totalIncome) * 100) : null

  return (
    <section aria-label="Resumo do mês">
      <dl className="grid grid-cols-2 gap-2.5 sm:gap-3 lg:grid-cols-4">
        <Kpi
          label="Entradas"
          value={summary.totalIncome}
          badge={<Percent value={summary.receivedIncome} total={summary.totalIncome} />}
          bar={
            summary.totalIncome > 0
              ? { done: summary.receivedIncome, total: summary.totalIncome, label: `${formatCurrency(summary.receivedIncome)} recebido de ${formatCurrency(summary.totalIncome)}` }
              : undefined
          }
        >
          <Progress total={summary.totalIncome} value={summary.receivedIncome} verb="recebido" />
        </Kpi>

        <Kpi label="Saídas" value={summary.totalExpense}>
          {spentShare === null ? <p>total do mês</p> : <p className={spentShare > 100 ? 'font-medium text-red-700' : ''}>{spentShare}% das entradas</p>}
        </Kpi>

        <Kpi label="Saldo previsto" value={summary.balance} tone={summary.balance < 0 ? 'bad' : 'good'}>
          <p>{summary.totalReserve > 0 ? 'depois de pagar e guardar' : 'entradas menos saídas'}</p>
        </Kpi>

        <Kpi
          label="Falta pagar este mês"
          value={toPay}
          badge={<Percent value={summary.paidExpense} total={summary.totalExpense} />}
          bar={
            summary.totalExpense > 0
              ? {
                  done: summary.paidExpense,
                  overdue: summary.overdueExpense,
                  total: summary.totalExpense,
                  label: `${formatCurrency(summary.paidExpense)} pago de ${formatCurrency(summary.totalExpense)}`,
                }
              : undefined
          }
        >
          <Progress total={summary.totalExpense} value={summary.paidExpense} verb="pago" />
          {summary.overdueExpense > 0 && (
            <p className="flex items-start gap-1.5 font-medium text-red-700">
              <span aria-hidden="true" className="mt-[5px] size-1.5 shrink-0 rounded-full bg-red-500" />
              {formatCurrency(summary.overdueExpense)} em atraso
            </p>
          )}
        </Kpi>
      </dl>
      {summary.totalReserve > 0 && <ReserveLine total={summary.totalReserve} saved={summary.savedReserve} />}
    </section>
  )
}

/** A reserva do mês numa linha própria: não é gasto (fica fora de "Saídas"), mas sai do saldo. */
function ReserveLine({ total, saved }: { total: number; saved: number }) {
  const done = saved >= total
  return (
    <div className="mt-2.5 flex items-center gap-3 rounded-xl bg-sky-50 px-3.5 py-2.5 ring-1 ring-sky-200/80 sm:mt-3 sm:px-4">
      <PiggyIcon className="size-5 shrink-0 text-sky-700" aria-hidden="true" />
      <div className="min-w-0 flex-1">
        <p className="flex flex-wrap items-baseline gap-x-2 text-sm">
          <span className="font-medium text-sky-900">Guardado no mês</span>
          <span className="font-semibold text-sky-900 tabular-nums">{formatCurrency(saved)}</span>
          <span className="text-xs text-sky-800/80 tabular-nums">{done ? 'tudo guardado' : `de ${formatCurrency(total)} previstos para a reserva`}</span>
        </p>
        <div className="mt-1.5 h-1 overflow-hidden rounded-full bg-sky-100" role="img" aria-label={`${formatCurrency(saved)} guardado de ${formatCurrency(total)}`}>
          <div className="h-full origin-left animate-grow rounded-full bg-sky-500" style={{ width: `${pct(saved, total)}%` }} />
        </div>
      </div>
    </div>
  )
}
