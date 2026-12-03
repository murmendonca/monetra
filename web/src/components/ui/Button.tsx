import type { ButtonHTMLAttributes } from 'react'

type Variant = 'primary' | 'soft' | 'secondary' | 'ghost' | 'danger' | 'danger-ghost'

const variants: Record<Variant, string> = {
  primary: 'bg-brand-700 text-white hover:bg-brand-800 disabled:bg-brand-700/50',
  /** Ação de adicionar dentro de um bloco: verde, mas sem competir com o botão principal da tela. */
  soft: 'bg-brand-50 text-brand-700 ring-1 ring-brand-200 hover:bg-brand-100 disabled:opacity-60',
  secondary: 'bg-white text-slate-800 ring-1 ring-slate-300 hover:bg-slate-50 disabled:opacity-60',
  ghost: 'text-slate-700 hover:bg-slate-100 disabled:opacity-60',
  danger: 'bg-red-700 text-white hover:bg-red-800 disabled:bg-red-700/50',
  'danger-ghost': 'text-red-700 ring-1 ring-red-200 hover:bg-red-50 disabled:opacity-60',
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant
  loading?: boolean
}

export function Button({ variant = 'primary', loading, disabled, className = '', children, ...props }: ButtonProps) {
  return (
    <button
      {...props}
      disabled={disabled || loading}
      className={`inline-flex min-h-11 shrink-0 items-center whitespace-nowrap justify-center gap-2 rounded-lg px-4 text-sm font-semibold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 disabled:cursor-not-allowed ${variants[variant]} ${className}`}
    >
      {loading ? 'Aguarde…' : children}
    </button>
  )
}
