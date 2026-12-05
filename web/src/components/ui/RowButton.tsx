import type { ButtonHTMLAttributes, ComponentType, SVGProps } from 'react'

interface RowButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  icon?: ComponentType<SVGProps<SVGSVGElement>>
  tone?: 'danger'
  loading?: boolean
}

/**
 * Ação de uma linha de lista (Renomear, Editar, Desativar...): pequena, mas com contorno e ícone,
 * para ser reconhecida como botão sem disputar com o conteúdo da linha.
 */
export function RowButton({ icon: Icon, tone, loading, disabled, className = '', children, ...props }: RowButtonProps) {
  return (
    <button
      type="button"
      {...props}
      disabled={disabled || loading}
      className={`inline-flex min-h-9 shrink-0 items-center gap-1.5 rounded-lg bg-white px-2.5 text-sm font-medium whitespace-nowrap ring-1 transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 disabled:cursor-not-allowed disabled:opacity-60 ${
        tone === 'danger' ? 'text-red-700 ring-red-200 hover:bg-red-50' : 'text-slate-700 ring-slate-200 hover:bg-slate-50 hover:text-slate-900 hover:ring-slate-300'
      } ${className}`}
    >
      {Icon && <Icon className={`size-4 shrink-0 ${tone === 'danger' ? '' : 'text-slate-400'}`} />}
      {loading ? 'Aguarde…' : children}
    </button>
  )
}
