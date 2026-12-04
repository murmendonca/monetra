import { useId, type ReactNode } from 'react'

interface PanelProps {
  title: ReactNode
  description?: ReactNode
  actions?: ReactNode
  children: ReactNode
}

/**
 * Card padrão da tela inicial. Cabeçalho com altura e ritmo fixos (título, linha de apoio, ações à direita)
 * e corpo que ocupa o resto da altura: lado a lado na mesma fileira, os cards têm a mesma altura e o
 * conteúdo começa na mesma linha.
 */
export function Panel({ title, description, actions, children }: PanelProps) {
  const titleId = useId()
  return (
    <section aria-labelledby={titleId} className="flex h-full min-w-0 flex-col rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-5">
      <header className={`mb-4 flex items-start justify-between gap-2 ${actions ? 'min-h-11' : ''}`}>
        <div className="min-w-0">
          <h2 id={titleId} className="text-base font-semibold text-balance text-slate-900">
            {title}
          </h2>
          {description && <div className="mt-0.5 text-sm text-slate-500">{description}</div>}
        </div>
        {actions && <div className="-mt-2 -mr-2 flex shrink-0 items-center">{actions}</div>}
      </header>
      <div className="flex min-h-0 flex-1 flex-col">{children}</div>
    </section>
  )
}
