import { PiggyIcon } from '@/components/ui/icons'
import { formatCurrency } from '@/lib/format'
import type { DashboardReserve } from '@/models/dashboard'

const shortMonths = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez']

/**
 * Reserva acumulada: tudo o que já foi marcado como guardado, até o fim do período. Com mais de um mês,
 * barrinhas mostram como o total cresceu mês a mês.
 */
export function ReservePanel({ reserve, single }: { reserve: DashboardReserve; single: boolean }) {
  const savedInPeriod = reserve.months.reduce((total, m) => total + m.saved, 0)
  const max = Math.max(...reserve.months.map((m) => m.accumulated), 1)

  return (
    <section aria-label="Reserva" className="flex flex-col gap-4 rounded-xl bg-sky-50 p-4 ring-1 ring-sky-200/80 sm:flex-row sm:items-end sm:justify-between sm:p-5">
      <div className="flex items-start gap-3">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-white text-sky-700 ring-1 ring-sky-200">
          <PiggyIcon className="size-5" aria-hidden="true" />
        </span>
        <div>
          <p className="text-[13px] font-medium text-sky-800">Total na reserva</p>
          <p className="mt-0.5 text-2xl font-semibold tracking-tight text-sky-950 tabular-nums">{formatCurrency(reserve.total)}</p>
          <p className="mt-0.5 text-xs text-sky-800/80 tabular-nums">
            {savedInPeriod > 0 ? `${formatCurrency(savedInPeriod)} guardado ${single ? 'neste mês' : 'no período'}` : `nada guardado ${single ? 'neste mês' : 'no período'}`}
          </p>
        </div>
      </div>

      {!single && (
        <ol className="flex h-16 items-end gap-1 sm:w-80" aria-label="Reserva acumulada mês a mês">
          {reserve.months.map((m) => (
            <li key={`${m.year}-${m.month}`} className="flex h-full min-w-0 flex-1 flex-col items-center justify-end gap-1">
              <span
                className="w-full origin-bottom animate-grow-y rounded-t bg-sky-400/80"
                style={{ height: `${Math.max(4, (m.accumulated / max) * 100)}%` }}
                title={`${shortMonths[m.month - 1]}/${String(m.year).slice(2)}: ${formatCurrency(m.accumulated)}`}
              />
              <span className="text-[10px] leading-none text-sky-800/70">{shortMonths[m.month - 1].charAt(0)}</span>
              <span className="sr-only">
                {shortMonths[m.month - 1]}/{m.year}: {formatCurrency(m.accumulated)}
              </span>
            </li>
          ))}
        </ol>
      )}
    </section>
  )
}
