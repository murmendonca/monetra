import { useId } from 'react'
import { ArrowDownIcon } from '@/components/ui/icons'
import { formatCurrency, maskAmount, parseCurrency, shiftMonth } from '@/lib/format'

const shortMonths = ['jan', 'fev', 'mar', 'abr', 'mai', 'jun', 'jul', 'ago', 'set', 'out', 'nov', 'dez']

interface Props {
  enabled: boolean
  onToggle: (enabled: boolean) => void
  /** Uma posição por parcela, da 1 até o total (texto já mascarado). */
  values: string[]
  onChange: (values: string[]) => void
  /** Primeira parcela mostrada (parcelamento já em andamento começa nela) e o mês em que ela cai. */
  firstNumber: number
  firstYear: number
  firstMonth: number
}

/**
 * "Valores diferentes por parcela": cada parcela com o seu valor (IPTU com a primeira maior, financiamento que cai…).
 * "Repetir nas seguintes" copia o valor de uma parcela para todas depois dela.
 */
export function InstallmentAmountsField({ enabled, onToggle, values, onChange, firstNumber, firstYear, firstMonth }: Props) {
  const id = useId()
  const shown = values.slice(firstNumber - 1)
  const parsed = shown.map(parseCurrency)
  const sum = parsed.reduce<number>((acc, v) => acc + (v ?? 0), 0)
  const total = values.length

  function setAt(index: number, value: string) {
    const next = [...values]
    next[index] = value
    onChange(next)
  }

  function repeatFrom(index: number) {
    onChange(values.map((v, i) => (i > index ? values[index] : v)))
  }

  return (
    <div className="space-y-3">
      <label className="flex items-start gap-3 text-sm">
        <input type="checkbox" checked={enabled} onChange={(e) => onToggle(e.target.checked)} className="mt-0.5 size-5 accent-brand-700" />
        <span>
          Valores diferentes por parcela
          <span className="block text-slate-500">Para quando as parcelas não são todas iguais. Você digita o valor de cada uma.</span>
        </span>
      </label>

      {enabled && shown.length > 0 && (
        <div className="rounded-xl ring-1 ring-slate-200">
          <ol className="max-h-80 divide-y divide-slate-100 overflow-y-auto overscroll-contain">
            {shown.map((value, offset) => {
              const index = firstNumber - 1 + offset
              const number = index + 1
              const when = shiftMonth(firstYear, firstMonth, offset)
              const invalid = value !== '' && parsed[offset] === null
              return (
                <li key={number} className="flex items-center gap-3 px-3 py-1.5">
                  <label htmlFor={`${id}-${number}`} className="w-20 shrink-0 text-sm">
                    <span className="block font-medium text-slate-900 tabular-nums">
                      {number}/{total}
                    </span>
                    <span className="block text-xs text-slate-500">
                      {shortMonths[when.month - 1]}/{String(when.year).slice(2)}
                    </span>
                  </label>
                  <div
                    className={`flex min-w-0 flex-1 items-baseline gap-1.5 rounded-lg border px-2.5 py-1.5 focus-within:ring-2 ${
                      invalid ? 'border-red-400 focus-within:ring-red-500/30' : 'border-slate-300 focus-within:border-brand-600 focus-within:ring-brand-600/30'
                    }`}
                  >
                    <span className="text-sm text-slate-400">R$</span>
                    <input
                      id={`${id}-${number}`}
                      inputMode="numeric"
                      autoComplete="off"
                      value={value}
                      onChange={(e) => setAt(index, maskAmount(e.target.value))}
                      placeholder="0,00"
                      className="w-full min-w-0 bg-transparent text-base font-semibold text-slate-900 tabular-nums outline-none placeholder:text-slate-300"
                    />
                  </div>
                  {number < total ? (
                    <button
                      type="button"
                      onClick={() => repeatFrom(index)}
                      aria-label={`Repetir o valor da parcela ${number} nas seguintes`}
                      title="Repetir nas seguintes"
                      className="flex size-9 shrink-0 items-center justify-center rounded-lg text-slate-500 ring-1 ring-slate-200 hover:bg-slate-50 hover:text-slate-900"
                    >
                      <ArrowDownIcon className="size-4" />
                    </button>
                  ) : (
                    <span className="size-9 shrink-0" aria-hidden />
                  )}
                </li>
              )
            })}
          </ol>
          <p className="flex justify-between border-t border-slate-100 px-3 py-2 text-sm">
            <span className="text-slate-500">{shown.length === 1 ? '1 parcela' : `${shown.length} parcelas`}</span>
            <span className="font-semibold text-slate-900 tabular-nums">{formatCurrency(sum)}</span>
          </p>
        </div>
      )}
    </div>
  )
}
