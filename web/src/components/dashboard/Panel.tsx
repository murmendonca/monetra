import { useId, type ReactNode } from 'react'

interface PanelProps {
  title: ReactNode
  /** Etiqueta curta ao lado do título (um número, um status). Texto explicativo não entra aqui. */
  meta?: ReactNode
  actions?: ReactNode
  children: ReactNode
}

/**
 * Card padrão da tela inicial: título curto, uma etiqueta opcional e ações à direita. Lado a lado na mesma
 * fileira, os cards têm a mesma altura e o conteúdo começa na mesma linha.
 */
export function Panel({ title, meta, actions, children }: PanelProps) {
  const titleId = useId()
  return (
    <section aria-labelledby={titleId} className="flex h-full min-w-0 flex-col rounded-xl bg-white p-4 ring-1 ring-slate-200/80 sm:p-5">
      <header className="mb-4 flex min-h-9 items-center justify-between gap-2">
        <div className="flex min-w-0 items-center gap-2">
          <h2 id={titleId} className="truncate text-[15px] font-semibold text-slate-900">
            {title}
          </h2>
          {meta}
        </div>
        {actions && <div className="-my-1 -mr-2 flex shrink-0 items-center">{actions}</div>}
      </header>
      <div className="flex min-h-0 flex-1 flex-col">{children}</div>
    </section>
  )
}

/** Etiqueta pequena ao lado do título do card. */
export function Tag({ children, tone = 'neutral', title }: { children: ReactNode; tone?: 'neutral' | 'good' | 'bad' | 'warn'; title?: string }) {
  const tones = {
    neutral: 'bg-slate-100 text-slate-600',
    good: 'bg-brand-50 text-brand-800',
    bad: 'bg-red-50 text-red-700',
    warn: 'bg-amber-50 text-amber-800',
  }
  return (
    <span title={title} className={`inline-flex shrink-0 items-center rounded-full px-2 text-xs leading-5 font-medium whitespace-nowrap tabular-nums ${tones[tone]}`}>
      {children}
    </span>
  )
}
