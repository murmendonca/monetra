/** Símbolo do Monetra: o mesmo "M" do ícone do app (public/icon.svg). */
export function LogoMark({ className = 'size-9' }: { className?: string }) {
  return (
    <svg viewBox="0 0 512 512" className={className} aria-hidden="true">
      <rect width="512" height="512" rx="112" fill="var(--color-brand-700)" />
      <path d="M136 360V168l120 112 120-112v192" fill="none" stroke="#fff" strokeWidth="48" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  )
}

/** Símbolo + nome. "light" para fundos escuros. */
export function Logo({ size = 'md', tone = 'brand', className = '' }: { size?: 'sm' | 'md' | 'lg'; tone?: 'brand' | 'light'; className?: string }) {
  const mark = { sm: 'size-7', md: 'size-9', lg: 'size-11' }[size]
  const text = { sm: 'text-lg', md: 'text-xl', lg: 'text-2xl' }[size]
  return (
    <span className={`inline-flex items-center gap-2.5 ${className}`}>
      {tone === 'light' ? (
        <svg viewBox="0 0 512 512" className={mark} aria-hidden="true">
          <rect width="512" height="512" rx="112" fill="#fff" />
          <path d="M136 360V168l120 112 120-112v192" fill="none" stroke="var(--color-brand-700)" strokeWidth="48" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      ) : (
        <LogoMark className={mark} />
      )}
      <span className={`${text} font-bold tracking-tight ${tone === 'light' ? 'text-white' : 'text-slate-900'}`}>Monetra</span>
    </span>
  )
}
