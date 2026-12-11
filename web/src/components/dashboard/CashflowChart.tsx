import { useState } from 'react'
import { formatCurrency, monthLabel } from '@/lib/format'
import type { DashboardMonth } from '@/models/dashboard'

const INCOME = 'var(--color-brand-600)'
const EXPENSE = 'var(--color-viz-expense)'

const shortMonth = new Intl.DateTimeFormat('pt-BR', { month: 'short', timeZone: 'UTC' })
const compact = new Intl.NumberFormat('pt-BR', { notation: 'compact', maximumFractionDigits: 1 })

const monthShort = (year: number, month: number) => shortMonth.format(new Date(Date.UTC(year, month - 1, 1))).replace('.', '')

/** Topo do eixo num número redondo (1, 2, 2,5 ou 5 × potência de 10). */
function niceMax(value: number) {
  if (value <= 0) return 1
  const power = 10 ** Math.floor(Math.log10(value))
  return ([1, 2, 2.5, 5, 10].find((f) => f * power >= value) ?? 10) * power
}

/**
 * Entradas e gastos mês a mês, em colunas lado a lado, com a média de gastos tracejada. Passar o mouse
 * (ou focar com o teclado) num mês mostra os valores e o saldo; a tabela escondida repete tudo para leitor de tela.
 */
export function CashflowChart({ months, averageExpense }: { months: DashboardMonth[]; averageExpense: number }) {
  const [active, setActive] = useState<number | null>(null)
  const top = niceMax(Math.max(0, ...months.flatMap((m) => [m.income, m.expense])))
  const ticks = [top, top / 2, 0]
  const pct = (v: number) => `${(v / top) * 100}%`
  const dense = months.length > 8

  return (
    <figure className="min-w-0">
      <figcaption className="mb-3 flex flex-wrap items-center justify-end gap-x-4 gap-y-1 text-xs text-slate-600">
        <span className="flex items-center gap-1.5">
          <span aria-hidden="true" className="size-2.5 rounded-sm" style={{ background: INCOME }} /> Entradas
        </span>
        <span className="flex items-center gap-1.5">
          <span aria-hidden="true" className="size-2.5 rounded-sm" style={{ background: EXPENSE }} /> Gastos
        </span>
        <span className="flex items-center gap-1.5">
          <span aria-hidden="true" className="w-3.5 border-t-[1.5px] border-dashed border-slate-500" /> Média de gastos
        </span>
      </figcaption>

      <div className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-2" aria-hidden="true">
        {/* Eixo: três marcas redondas, compactas ("20 mil"). */}
        <div className="relative h-48 w-10 text-right text-[11px] text-slate-400 tabular-nums">
          {ticks.map((t, i) => (
            <span key={t} className="absolute right-0 -translate-y-1/2" style={{ top: `${(i / 2) * 100}%` }}>
              {compact.format(t)}
            </span>
          ))}
        </div>

        <div className="relative h-48" onMouseLeave={() => setActive(null)}>
          {ticks.map((t, i) => (
            <span key={t} className="absolute inset-x-0 border-t border-slate-100" style={{ top: `${(i / 2) * 100}%` }} />
          ))}
          {averageExpense > 0 && (
            <span className="pointer-events-none absolute inset-x-0 z-10 border-t-[1.5px] border-dashed border-slate-500/70" style={{ bottom: pct(averageExpense) }}>
              <span className="absolute right-0 bottom-0.5 rounded bg-white/90 px-1 text-[11px] font-medium text-slate-600 tabular-nums">
                média {formatCurrency(averageExpense)}
              </span>
            </span>
          )}

          <div className="absolute inset-0 flex">
            {months.map((m, i) => {
              const on = active === i
              const align = i < 2 ? 'left-0' : i > months.length - 3 ? 'right-0' : 'left-1/2 -translate-x-1/2'
              return (
                <div
                  key={`${m.year}-${m.month}`}
                  tabIndex={0}
                  onMouseEnter={() => setActive(i)}
                  onFocus={() => setActive(i)}
                  onBlur={() => setActive(null)}
                  className={`relative flex h-full min-w-0 flex-1 items-end justify-center gap-0.5 rounded-md outline-none focus-visible:ring-2 focus-visible:ring-brand-600 ${on ? 'bg-slate-100/70' : ''}`}
                >
                  <span
                    className="w-full max-w-3.5 origin-bottom animate-grow-y rounded-t-[4px]"
                    style={{ height: pct(m.income), background: INCOME, opacity: active === null || on ? 1 : 0.45, animationDelay: `${i * 40}ms` }}
                  />
                  <span
                    className="w-full max-w-3.5 origin-bottom animate-grow-y rounded-t-[4px]"
                    style={{ height: pct(m.expense), background: EXPENSE, opacity: active === null || on ? 1 : 0.45, animationDelay: `${i * 40 + 20}ms` }}
                  />
                  {on && (
                    <div
                      className={`pointer-events-none absolute bottom-full z-20 mb-2 w-44 rounded-lg bg-white p-2.5 text-xs shadow-[0_8px_24px_-8px_rgb(15_23_42/0.25)] ring-1 ring-slate-200 ${align}`}
                    >
                      <p className="mb-1.5 font-semibold text-slate-900">{monthLabel(m.year, m.month)}</p>
                      <Row color={INCOME} label="Entradas" value={m.income} />
                      <Row color={EXPENSE} label="Gastos" value={m.expense} />
                      <div className="mt-1.5 flex justify-between border-t border-slate-100 pt-1.5 font-semibold tabular-nums">
                        <span className="text-slate-600">Saldo</span>
                        <span className={m.balance < 0 ? 'text-red-700' : 'text-slate-900'}>{formatCurrency(m.balance)}</span>
                      </div>
                    </div>
                  )}
                </div>
              )
            })}
          </div>
        </div>

        <span />
        <div className="mt-2 flex text-[11px] text-slate-500">
          {months.map((m, i) => (
            <span key={`${m.year}-${m.month}`} className={`min-w-0 flex-1 text-center ${active === i ? 'font-semibold text-slate-900' : ''}`}>
              {/* Muitos meses: só um rótulo sim, outro não, para não amontoar. */}
              {!dense || i % 2 === 0 || active === i ? monthShort(m.year, m.month) : ''}
            </span>
          ))}
        </div>
      </div>

      <table className="sr-only">
        <caption>Entradas e gastos por mês</caption>
        <thead>
          <tr>
            <th>Mês</th>
            <th>Entradas</th>
            <th>Gastos</th>
            <th>Saldo</th>
          </tr>
        </thead>
        <tbody>
          {months.map((m) => (
            <tr key={`${m.year}-${m.month}`}>
              <td>{monthLabel(m.year, m.month)}</td>
              <td>{formatCurrency(m.income)}</td>
              <td>{formatCurrency(m.expense)}</td>
              <td>{formatCurrency(m.balance)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}

function Row({ color, label, value }: { color: string; label: string; value: number }) {
  return (
    <div className="flex items-center justify-between gap-2 py-0.5 tabular-nums">
      <span className="flex items-center gap-1.5 text-slate-600">
        <span aria-hidden="true" className="size-2 rounded-sm" style={{ background: color }} />
        {label}
      </span>
      <span className="font-medium text-slate-900">{formatCurrency(value)}</span>
    </div>
  )
}
