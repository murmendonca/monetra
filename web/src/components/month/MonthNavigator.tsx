import { useLayoutEffect, useRef } from 'react'
import { Link } from 'react-router-dom'
import { ChevronLeftIcon, ChevronRightIcon } from '@/components/ui/icons'
import { currentMonth, monthLabel, shiftMonth } from '@/lib/format'
import type { MonthNavState } from '@/hooks/useMonthSwipe'

const shortMonths = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez']
/** Quantos meses antes e depois do escolhido aparecem na faixa. */
const RANGE = 12

/** Para que lado o mês de destino fica (o mês novo entra deslizando de lá). */
function direction(from: { year: number; month: number }, to: { year: number; month: number }): MonthNavState {
  const delta = to.year * 12 + to.month - (from.year * 12 + from.month)
  return delta === 0 ? null : { dir: delta > 0 ? 1 : -1 }
}

/**
 * Faixa de meses, como nos apps de banco: o mês aberto fica no meio, destacado, e os vizinhos ao lado.
 * Rola de lado com o dedo (ou a roda do mouse) e um toque troca de mês. O mês de hoje tem um pontinho embaixo
 * e cada virada de ano ganha o ano escrito. No desktop, setas nas pontas vão para o mês anterior e o seguinte.
 */
export function MonthNavigator({ year, month }: { year: number; month: number }) {
  const strip = useRef<HTMLDivElement>(null)
  const today = currentMonth()
  const prev = shiftMonth(year, month, -1)
  const next = shiftMonth(year, month, 1)
  const months = Array.from({ length: RANGE * 2 + 1 }, (_, i) => shiftMonth(year, month, i - RANGE))

  // Abre com o mês escolhido no meio da faixa (sem animar: a página inteira já está entrando).
  useLayoutEffect(() => {
    const el = strip.current
    const selected = el?.querySelector<HTMLElement>('[aria-current="page"]')
    if (!el || !selected) return
    el.scrollLeft = selected.offsetLeft - (el.clientWidth - selected.offsetWidth) / 2
  }, [year, month])

  const arrowClass =
    'pressable hidden size-9 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-brand-600 sm:flex'

  return (
    <nav aria-label="Meses" className="flex min-w-0 flex-1 items-center gap-1">
      {/* O título da página continua existindo para leitores de tela; na tela, quem diz o mês é a faixa. */}
      <h1 className="sr-only">{monthLabel(year, month)}</h1>
      <Link to={`/mes/${prev.year}/${prev.month}`} state={{ dir: -1 } satisfies MonthNavState} className={arrowClass} aria-label={`Ir para ${monthLabel(prev.year, prev.month)}`}>
        <ChevronLeftIcon className="size-[18px]" />
      </Link>

      <div
        ref={strip}
        className="relative flex min-w-0 flex-1 snap-x items-center gap-1 overflow-x-auto overscroll-x-contain py-1 [mask-image:linear-gradient(to_right,transparent,black_20px,black_calc(100%-20px),transparent)] [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
      >
        {months.map((m) => {
          const selected = m.year === year && m.month === month
          const isToday = m.year === today.year && m.month === today.month
          const label = monthLabel(m.year, m.month)
          return (
            <div key={`${m.year}-${m.month}`} className="flex shrink-0 items-center gap-1">
              {/* Virada de ano: o ano aparece antes de janeiro. */}
              {m.month === 1 && !selected && <span className="px-1 text-xs font-semibold text-slate-400 tabular-nums">{m.year}</span>}
              <Link
                to={`/mes/${m.year}/${m.month}`}
                state={direction({ year, month }, m)}
                aria-current={selected ? 'page' : undefined}
                aria-label={isToday ? `${label} (mês atual)` : label}
                className={`pressable relative flex min-h-9 snap-center items-center rounded-full px-3.5 text-sm whitespace-nowrap focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-brand-600 ${
                  selected
                    ? 'bg-brand-700 font-semibold text-white shadow-sm'
                    : isToday
                      ? 'font-semibold text-brand-800 hover:bg-brand-50'
                      : 'font-medium text-slate-600 hover:bg-slate-100 hover:text-slate-900'
                }`}
              >
                {shortMonths[m.month - 1]}
                {selected && <span className="ml-1 font-medium text-white/75 tabular-nums">{m.year}</span>}
                {isToday && !selected && <span aria-hidden="true" className="absolute bottom-1 left-1/2 size-1 -translate-x-1/2 rounded-full bg-brand-600" />}
              </Link>
            </div>
          )
        })}
      </div>

      <Link to={`/mes/${next.year}/${next.month}`} state={{ dir: 1 } satisfies MonthNavState} className={arrowClass} aria-label={`Ir para ${monthLabel(next.year, next.month)}`}>
        <ChevronRightIcon className="size-[18px]" />
      </Link>
    </nav>
  )
}
