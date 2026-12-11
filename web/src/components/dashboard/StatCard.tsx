import type { ReactNode } from 'react'

type Tone = 'plain' | 'good' | 'bad'

const card: Record<Tone, string> = {
  plain: 'bg-white ring-slate-200/80 hover:ring-slate-300',
  good: 'bg-brand-50 ring-brand-200 hover:ring-brand-300',
  bad: 'bg-red-50 ring-red-200 hover:ring-red-300',
}
const label: Record<Tone, string> = { plain: 'text-slate-500', good: 'text-brand-800', bad: 'text-red-800' }
const value: Record<Tone, string> = { plain: 'text-slate-900', good: 'text-brand-900', bad: 'text-red-700' }

/** Número do período no mesmo formato dos cards do mês: bloco próprio, rótulo, valor e uma linha curta. */
export function StatCard({ title, amount, tone = 'plain', note }: { title: string; amount: string; tone?: Tone; note?: ReactNode }) {
  return (
    <div
      className={`min-w-0 rounded-xl p-3.5 ring-1 transition-[transform,box-shadow] duration-300 ease-(--ease-out-expo) hover:-translate-y-0.5 hover:shadow-[0_8px_20px_-8px_rgb(15_23_42/0.18)] sm:p-4 ${card[tone]}`}
    >
      <dt className={`truncate text-xs font-medium sm:text-[13px] ${label[tone]}`}>{title}</dt>
      <dd className={`mt-1.5 text-lg font-semibold tracking-tight whitespace-nowrap tabular-nums sm:text-2xl ${value[tone]}`}>{amount}</dd>
      {note && <dd className="mt-1 truncate text-xs text-slate-600 tabular-nums">{note}</dd>}
    </div>
  )
}
