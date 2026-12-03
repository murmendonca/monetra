import { useState } from 'react'
import { formatCurrency, formatPercent } from '@/lib/format'
import type { DashboardCategory } from '@/models/dashboard'
import { Panel } from './Panel'

const VISIBLE = 8

/**
 * Onde foi o dinheiro, por categoria (Mercado, Saúde, Escola…). Faturas de cartão entram quebradas pelas
 * categorias das compras. "Sem categoria" fica por último e em cinza, para não competir com as de verdade.
 */
export function CategoryBreakdown({ categories }: { categories: DashboardCategory[] }) {
  const [showAll, setShowAll] = useState(false)
  const max = Math.max(...categories.map((c) => c.total), 0)
  const items = showAll ? categories : categories.slice(0, VISIBLE)
  const onlyUncategorized = categories.length > 0 && categories.every((c) => c.categoryId === null)

  return (
    <Panel title="Gastos por categoria" description="Faturas de cartão entram divididas pelas compras.">
      {categories.length === 0 ? (
        <p className="text-sm text-slate-500">Nenhum gasto no período.</p>
      ) : (
        <>
          {onlyUncategorized && (
            <p className="mb-3 rounded-lg bg-slate-50 px-3 py-2 text-sm text-slate-600">
              Nenhum gasto tem categoria ainda. Escolha uma ao lançar ou editar, ou cadastre as suas em Configurações.
            </p>
          )}
          <ul className="grid gap-x-8 lg:grid-cols-2">
            {items.map((c) => {
              const none = c.categoryId === null
              return (
                <li key={c.categoryId ?? 'none'} className="border-b border-slate-100 py-3">
                  <div className="flex items-baseline justify-between gap-3 text-sm">
                    <span className={`truncate font-medium ${none ? 'text-slate-500' : 'text-slate-900'}`}>{c.name}</span>
                    <span className="shrink-0 tabular-nums">
                      <span className="mr-2 text-xs text-slate-500">{formatPercent(c.share)}</span>
                      <span className="font-semibold text-slate-900">{formatCurrency(c.total)}</span>
                    </span>
                  </div>
                  <div className="mt-2 h-2 rounded-r-full bg-slate-100">
                    <div
                      className="h-2 rounded-r-full"
                      style={{ width: `${max ? (c.total / max) * 100 : 0}%`, backgroundColor: none ? '#cbd5e1' : 'var(--color-viz-expense)' }}
                    />
                  </div>
                </li>
              )
            })}
          </ul>
          {categories.length > VISIBLE && (
            <button onClick={() => setShowAll((v) => !v)} className="mt-1 min-h-11 self-start text-sm font-medium text-brand-700 hover:underline">
              {showAll ? 'Mostrar menos' : `Ver todas (${categories.length})`}
            </button>
          )}
        </>
      )}
    </Panel>
  )
}
