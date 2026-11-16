import { useState } from 'react'
import { BalanceChart } from '@/components/dashboard/BalanceChart'
import { CurrentMonthPanel } from '@/components/dashboard/CurrentMonthPanel'
import { GroupBreakdown } from '@/components/dashboard/GroupBreakdown'
import { IncomeExpenseChart } from '@/components/dashboard/IncomeExpenseChart'
import { InstallmentOutlook } from '@/components/dashboard/InstallmentOutlook'
import { TopExpenses } from '@/components/dashboard/TopExpenses'
import { Alert } from '@/components/ui/Alert'
import { useDashboard } from '@/hooks/useDashboard'
import { useWorkspace } from '@/hooks/useWorkspace'
import { currentMonth, formatCurrency, monthLabel, shiftMonth } from '@/lib/format'
import type { Dashboard, Period } from '@/models/dashboard'

type PeriodKey = '6m' | '12m' | 'year' | 'all'

const periodOptions: { key: PeriodKey; label: string }[] = [
  { key: '6m', label: '6 meses' },
  { key: '12m', label: '12 meses' },
  { key: 'year', label: 'Este ano' },
  { key: 'all', label: 'Tudo' },
]

function periodFor(key: PeriodKey, range: Dashboard | undefined): Period {
  const now = currentMonth()
  if (key === 'year') return { fromYear: now.year, fromMonth: 1, toYear: now.year, toMonth: 12 }
  if (key === 'all' && range?.firstYear && range.firstMonth && range.lastYear && range.lastMonth)
    return { fromYear: range.firstYear, fromMonth: range.firstMonth, toYear: range.lastYear, toMonth: range.lastMonth }
  const from = shiftMonth(now.year, now.month, key === '6m' ? -5 : -11)
  return { fromYear: from.year, fromMonth: from.month, toYear: now.year, toMonth: now.month }
}

export function DashboardPage() {
  const { active } = useWorkspace()
  const now = currentMonth()
  const [periodKey, setPeriodKey] = useState<PeriodKey>('12m')
  // "Tudo" precisa saber o primeiro e o último mês do espaço, que vêm na própria resposta.
  const [range, setRange] = useState<Dashboard>()
  const period = periodFor(periodKey, range)
  const { data, isLoading, isFetching, error } = useDashboard(active.id, period)

  if (data && data !== range && (range?.firstYear !== data.firstYear || range?.lastYear !== data.lastYear || range?.lastMonth !== data.lastMonth))
    setRange(data)

  return (
    <div className="space-y-4 sm:space-y-5">
      <h1 className="text-2xl font-bold tracking-tight">Visão geral</h1>

      <div className="grid grid-cols-1 items-start gap-4 sm:gap-5 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.4fr)]">
        <div className="space-y-4 sm:space-y-5">
          <CurrentMonthPanel workspaceId={active.id} year={now.year} month={now.month} />
          <InstallmentOutlook workspaceId={active.id} />
        </div>

        <section className="space-y-4 sm:space-y-5" aria-labelledby="period-title">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h2 id="period-title" className="font-semibold text-slate-900">
              {monthLabel(period.fromYear, period.fromMonth)} a {monthLabel(period.toYear, period.toMonth)}
            </h2>
            <div role="radiogroup" aria-label="Período da análise" className="flex w-full rounded-lg bg-slate-200/70 p-0.5 text-sm sm:w-auto">
              {periodOptions.map((option) => (
                <button
                  key={option.key}
                  role="radio"
                  aria-checked={periodKey === option.key}
                  disabled={option.key === 'all' && !range?.firstYear}
                  onClick={() => setPeriodKey(option.key)}
                  className={`min-h-9 flex-1 whitespace-nowrap rounded-md px-2 font-medium transition-colors disabled:opacity-50 sm:flex-none sm:px-3 ${
                    periodKey === option.key ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
                  }`}
                >
                  {option.label}
                </button>
              ))}
            </div>
          </div>

          {error && <Alert>{error.message}</Alert>}
          {isLoading && <div className="h-40 animate-pulse rounded-xl bg-white ring-1 ring-slate-200" />}

          {data && (
            <div className={`space-y-4 transition-opacity sm:space-y-5 ${isFetching ? 'opacity-60' : ''}`}>
              {data.totals.monthsWithData === 0 ? (
                <p className="rounded-xl bg-white px-4 py-6 text-center text-sm text-slate-500 ring-1 ring-slate-200">
                  Nenhum mês com lançamentos neste período.
                </p>
              ) : (
                <>
                  <dl className="grid grid-cols-2 gap-x-4 gap-y-3 rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:grid-cols-4 sm:p-5 lg:grid-cols-2">
                    <Figure label="Entradas" value={data.totals.income} />
                    <Figure label="Gastos" value={data.totals.expense} />
                    <Figure label="Saldo do período" value={data.totals.balance} tone={data.totals.balance < 0 ? 'negative' : 'positive'} />
                    <Figure
                      label="Gasto médio por mês"
                      value={data.totals.averageExpense}
                      hint={`em ${data.totals.monthsWithData} ${data.totals.monthsWithData === 1 ? 'mês' : 'meses'}`}
                    />
                  </dl>
                  <IncomeExpenseChart months={data.months} />
                  <BalanceChart months={data.months} />
                </>
              )}
            </div>
          )}
        </section>
      </div>

      {data && data.totals.monthsWithData > 0 && (
        <div className={`grid grid-cols-1 items-start gap-4 transition-opacity sm:gap-5 lg:grid-cols-2 ${isFetching ? 'opacity-60' : ''}`}>
          <GroupBreakdown groups={data.groups} />
          <TopExpenses items={data.topExpenses} />
        </div>
      )}
    </div>
  )
}

function Figure({ label, value, hint, tone = 'default' }: { label: string; value: number; hint?: string; tone?: 'default' | 'positive' | 'negative' }) {
  const color = tone === 'positive' ? 'text-emerald-700' : tone === 'negative' ? 'text-red-700' : 'text-slate-900'
  return (
    <div className="min-w-0">
      <dt className="text-xs text-slate-500 sm:text-sm">{label}</dt>
      <dd className={`mt-0.5 whitespace-nowrap text-base font-bold tracking-tight tabular-nums sm:text-lg ${color}`}>{formatCurrency(value)}</dd>
      {hint && <dd className="text-xs text-slate-500">{hint}</dd>}
    </div>
  )
}
