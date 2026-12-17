import { Link } from 'react-router-dom'
import { ChevronLeftIcon, ChevronRightIcon } from '@/components/ui/icons'
import { monthLabel, shiftMonth } from '@/lib/format'
import type { MonthNavState } from '@/hooks/useMonthSwipe'

export function MonthNavigator({ year, month }: { year: number; month: number }) {
  const prev = shiftMonth(year, month, -1)
  const next = shiftMonth(year, month, 1)
  const linkClass = 'pressable flex min-h-11 min-w-10 shrink-0 items-center justify-center rounded-lg text-slate-600 hover:bg-slate-100 hover:text-slate-900'

  return (
    <div className="flex min-w-0 items-center gap-0.5 sm:gap-1">
      <Link to={`/mes/${prev.year}/${prev.month}`} state={{ dir: -1 } satisfies MonthNavState} className={linkClass} aria-label={`Ir para ${monthLabel(prev.year, prev.month)}`}>
        <ChevronLeftIcon />
      </Link>
      <h1 className="min-w-0 truncate text-center text-base font-bold tracking-tight min-[360px]:min-w-36 min-[380px]:text-xl sm:min-w-44 sm:text-2xl">
        {/* Em telas muito estreitas o mês vai abreviado para caber ao lado do botão de fechar. */}
        <span className="min-[360px]:hidden">{monthLabel(year, month).replace(/^(\S{3})\S*/, '$1.')}</span>
        <span className="hidden min-[360px]:inline">{monthLabel(year, month)}</span>
      </h1>
      <Link to={`/mes/${next.year}/${next.month}`} state={{ dir: 1 } satisfies MonthNavState} className={linkClass} aria-label={`Ir para ${monthLabel(next.year, next.month)}`}>
        <ChevronRightIcon />
      </Link>
    </div>
  )
}
