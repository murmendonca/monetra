import { Link } from 'react-router-dom'
import { monthLabel, shiftMonth } from '@/lib/format'

export function MonthNavigator({ year, month }: { year: number; month: number }) {
  const prev = shiftMonth(year, month, -1)
  const next = shiftMonth(year, month, 1)
  const linkClass = 'flex min-h-11 min-w-11 items-center justify-center rounded-lg text-2xl text-slate-600 hover:bg-slate-100'

  return (
    <div className="flex items-center gap-1">
      <Link to={`/mes/${prev.year}/${prev.month}`} className={linkClass} aria-label={`Ir para ${monthLabel(prev.year, prev.month)}`}>
        ‹
      </Link>
      <h1 className="min-w-36 text-center text-lg font-bold tracking-tight min-[380px]:text-xl sm:min-w-44 sm:text-2xl">{monthLabel(year, month)}</h1>
      <Link to={`/mes/${next.year}/${next.month}`} className={linkClass} aria-label={`Ir para ${monthLabel(next.year, next.month)}`}>
        ›
      </Link>
    </div>
  )
}
