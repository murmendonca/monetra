import type { ButtonHTMLAttributes, ComponentType, SVGProps } from 'react'

interface RowButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  icon?: ComponentType<SVGProps<SVGSVGElement>>
  tone?: 'danger'
  loading?: boolean
  /** No celular mostra só o ícone (o aria-label diz a ação); o texto aparece a partir de telas médias. */
  compact?: boolean
}

/**
 * Ação de uma linha de lista (Renomear, Editar, Desativar...): pequena, mas com contorno e ícone,
 * para ser reconhecida como botão sem disputar com o conteúdo da linha.
 */
export function RowButton({ icon: Icon, tone, loading, compact, disabled, className = '', children, ...props }: RowButtonProps) {
  return (
    <button
      type="button"
      {...props}
      disabled={disabled || loading}
      className={`inline-flex min-h-9 shrink-0 items-center justify-center gap-1.5 rounded-lg bg-white ${compact ? 'min-w-9 px-2 sm:px-2.5' : 'px-2.5'} text-sm font-medium whitespace-nowrap ring-1 transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 disabled:cursor-not-allowed disabled:opacity-60 ${
        tone === 'danger' ? 'text-red-700 ring-red-200 hover:bg-red-50' : 'text-slate-700 ring-slate-200 hover:bg-slate-50 hover:text-slate-900 hover:ring-slate-300'
      } ${className}`}
    >
      {Icon && <Icon className={`size-4 shrink-0 ${tone === 'danger' ? '' : 'text-slate-400'}`} />}
      {loading ? <span className={compact ? 'sr-only sm:not-sr-only' : undefined}>Aguarde…</span> : compact ? <span className="sr-only sm:not-sr-only">{children}</span> : children}
    </button>
  )
}
