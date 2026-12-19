import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { CommitmentsPanel } from '@/components/templates/CommitmentsPanel'
import { Dialog } from '@/components/ui/Dialog'
import { GroupBreakdown } from '@/components/dashboard/GroupBreakdown'
import { MonthHealth } from '@/components/dashboard/MonthHealth'
import { PaymentForecast } from '@/components/dashboard/PaymentForecast'
import { CashflowChart } from '@/components/dashboard/CashflowChart'
import { Panel } from '@/components/dashboard/Panel'
import { CategoryBreakdown } from '@/components/dashboard/CategoryBreakdown'
import { InstallmentOutlook } from '@/components/dashboard/InstallmentOutlook'
import { TopExpenses } from '@/components/dashboard/TopExpenses'
import { StatCard } from '@/components/dashboard/StatCard'
import { ReservePanel } from '@/components/dashboard/ReservePanel'
import { Alert } from '@/components/ui/Alert'
import { useDashboard } from '@/hooks/useDashboard'
import { useWorkspace } from '@/hooks/useWorkspace'
import { currentMonth, formatCurrency, monthLabel, shiftMonth, todayIso } from '@/lib/format'
import type { Dashboard, Period } from '@/models/dashboard'

type PeriodKey = 'month' | '6m' | '12m' | 'year' | 'all'

const today = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' })

/** "quinta-feira, 4 de dezembro" no fuso de São Paulo (todayIso já resolve o dia certo). */
function todayLabel() {
  const [y, m, d] = todayIso().split('-').map(Number)
  return today.format(new Date(Date.UTC(y, m - 1, d)))
}

const periodOptions: { key: PeriodKey; label: string }[] = [
  { key: 'month', label: 'Este mês' },
  { key: '6m', label: '6 meses' },
  { key: '12m', label: '12 meses' },
  { key: 'year', label: 'Este ano' },
  { key: 'all', label: 'Tudo' },
]

function periodFor(key: PeriodKey, range: Dashboard | undefined): Period {
  const now = currentMonth()
  if (key === 'month') return { fromYear: now.year, fromMonth: now.month, toYear: now.year, toMonth: now.month }
  if (key === 'year') return { fromYear: now.year, fromMonth: 1, toYear: now.year, toMonth: 12 }
  if (key === 'all' && range?.firstYear && range.firstMonth && range.lastYear && range.lastMonth)
    return { fromYear: range.firstYear, fromMonth: range.firstMonth, toYear: range.lastYear, toMonth: range.lastMonth }
  const from = shiftMonth(now.year, now.month, key === '6m' ? -5 : -11)
  return { fromYear: from.year, fromMonth: from.month, toYear: now.year, toMonth: now.month }
}

export function DashboardPage() {
  const { active } = useWorkspace()
  const now = currentMonth()
  const [periodKey, setPeriodKey] = useState<PeriodKey>('month')
  // "Tudo" precisa saber o primeiro e o último mês do espaço, que vêm na própria resposta.
  const [range, setRange] = useState<Dashboard>()
  const period = periodFor(periodKey, range)
  const single = period.fromYear === period.toYear && period.fromMonth === period.toMonth
  const { data, isLoading, isFetching, error } = useDashboard(active.id, period)
  // A lista de fixos e parcelas abre numa gaveta; "?fixos=1" na URL (ex.: vindo de /fixos) já abre aberta.
  const [params, setParams] = useSearchParams()
  const commitmentsOpen = params.has('fixos')
  const setCommitmentsOpen = (open: boolean) => setParams(open ? { fixos: '1' } : {}, { replace: true })

  if (data && data !== range && (range?.firstYear !== data.firstYear || range?.lastYear !== data.lastYear || range?.lastMonth !== data.lastMonth)) setRange(data)

  return (
    <div className="animate-rise space-y-4 sm:space-y-5">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">Início</h1>
        <p className="mt-0.5 text-sm text-slate-500 first-letter:uppercase">{todayLabel()}</p>
      </div>

      {/* Cada fileira é uma grade própria: os cards lado a lado têm a mesma altura e o conteúdo começa na mesma linha. */}
      <div className="grid grid-cols-1 gap-4 sm:gap-5 lg:grid-cols-2 xl:grid-cols-3">
        <MonthHealth workspaceId={active.id} year={now.year} month={now.month} />
        <PaymentForecast workspaceId={active.id} year={now.year} month={now.month} />
        <div className="lg:col-span-2 xl:col-span-1">
          <InstallmentOutlook workspaceId={active.id} onManage={() => setCommitmentsOpen(true)} />
        </div>
      </div>

      <section aria-labelledby="period-title" className="space-y-4 pt-2 sm:space-y-5 sm:pt-4">
        <div className="flex flex-wrap items-end justify-between gap-x-4 gap-y-3">
          <div>
            <h2 id="period-title" className="text-lg font-semibold tracking-tight text-slate-900">
              Análise
            </h2>
            <p className="text-sm text-slate-500">
              {single ? monthLabel(period.fromYear, period.fromMonth) : `${monthLabel(period.fromYear, period.fromMonth)} a ${monthLabel(period.toYear, period.toMonth)}`}
            </p>
          </div>
          <div role="radiogroup" aria-label="Período da análise" className="flex w-full rounded-lg bg-slate-200/60 p-0.5 text-sm sm:w-auto">
            {periodOptions.map((option) => (
              <button
                key={option.key}
                role="radio"
                aria-checked={periodKey === option.key}
                disabled={option.key === 'all' && !range?.firstYear}
                onClick={() => setPeriodKey(option.key)}
                className={`min-h-9 flex-1 whitespace-nowrap rounded-md px-1.5 font-medium transition-colors disabled:opacity-50 sm:flex-none sm:px-3 ${
                  periodKey === option.key ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-900/5' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                {option.label}
              </button>
            ))}
          </div>
        </div>

        {error && <Alert>{error.message}</Alert>}
        {isLoading && <div className="h-40 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />}

        {data && data.totals.monthsWithData === 0 && (
          <p className="rounded-xl bg-white px-4 py-6 text-center text-sm text-slate-500 ring-1 ring-slate-200/80">Sem lançamentos no período.</p>
        )}

        {data && data.totals.monthsWithData > 0 && (
          <div className={`space-y-4 transition-opacity sm:space-y-5 ${isFetching ? 'opacity-60' : ''}`}>
            <dl className="grid grid-cols-2 gap-2.5 sm:gap-3 lg:grid-cols-4">
              <StatCard title="Entradas" amount={formatCurrency(data.totals.income)} note={single ? undefined : `média ${formatCurrency(data.totals.averageIncome)}/mês`} />
              <StatCard
                title="Gastos"
                amount={formatCurrency(data.totals.expense)}
                note={data.totals.income > 0 ? `${Math.round((data.totals.expense / data.totals.income) * 100)}% das entradas` : undefined}
              />
              <StatCard
                title="Saldo"
                amount={formatCurrency(data.totals.balance)}
                tone={data.totals.balance < 0 ? 'bad' : 'good'}
                note={data.totals.reserve > 0 ? `${formatCurrency(data.totals.reserve)} p/ reserva` : undefined}
              />
              {/* Num mês só, "média por mês" repetiria os gastos: mostra quanto já foi pago. */}
              {single ? (
                <StatCard
                  title="Já pago"
                  amount={formatCurrency(data.months[0]?.paidExpense ?? 0)}
                  note={data.totals.expense > 0 ? `${Math.round(((data.months[0]?.paidExpense ?? 0) / data.totals.expense) * 100)}% dos gastos` : undefined}
                />
              ) : (
                <StatCard
                  title="Gasto médio / mês"
                  amount={formatCurrency(data.totals.averageExpense)}
                  note={`${data.totals.monthsWithData} ${data.totals.monthsWithData === 1 ? 'mês' : 'meses'}`}
                />
              )}
            </dl>

            {data.reserve && <ReservePanel reserve={data.reserve} single={single} />}

            {/* Mês a mês só faz sentido com mais de um mês: num mês só, os cartões acima já dizem tudo. */}
            {!single && (
              <Panel title="Entradas × gastos">
                <CashflowChart months={data.months} averageExpense={data.totals.averageExpense} />
              </Panel>
            )}

            <div className="grid grid-cols-1 gap-4 sm:gap-5 lg:grid-cols-2">
              <GroupBreakdown groups={data.groups} single={single} />
              <TopExpenses items={data.topExpenses} />
            </div>

            {/* Categorias só aparecem quando já se usa: sem nenhuma, seria um card só com "Sem categoria". */}
            {data.categories?.some((c) => c.categoryId !== null) && <CategoryBreakdown categories={data.categories} />}
          </div>
        )}
      </section>

      <Dialog variant="drawer" open={commitmentsOpen} title="Fixos e parcelas" onClose={() => setCommitmentsOpen(false)}>
        <CommitmentsPanel />
      </Dialog>
    </div>
  )
}
