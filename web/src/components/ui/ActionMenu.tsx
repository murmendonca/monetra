import { useEffect, useId, useLayoutEffect, useRef, useState, type ComponentType, type SVGProps } from 'react'
import { createPortal } from 'react-dom'
import { DotsIcon } from './icons'

export interface MenuAction {
  label: string
  icon?: ComponentType<SVGProps<SVGSVGElement>>
  tone?: 'danger'
  onSelect: () => void
}

/**
 * Botão "⋯" com um menu de ações. O menu vai para o <body> (portal) para não ser cortado por
 * containers com overflow escondido, e fica preso ao botão; fecha com Esc, clique fora, rolagem ou ao escolher.
 */
/** `ghost`: sem contorno, para linhas de lista onde o "⋯" se repete e não pode pesar mais que o conteúdo. */
export function ActionMenu({ label, actions, variant = 'outline' }: { label: string; actions: MenuAction[]; variant?: 'outline' | 'ghost' }) {
  const [open, setOpen] = useState(false)
  const [pos, setPos] = useState<{ top: number; right: number; up: boolean } | null>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const menuRef = useRef<HTMLDivElement>(null)
  const menuId = useId()

  useLayoutEffect(() => {
    if (!open || !buttonRef.current) return
    const rect = buttonRef.current.getBoundingClientRect()
    // Perto do fim da tela (ou acima da barra de baixo do celular), abre para cima.
    const up = window.innerHeight - rect.bottom < 48 * actions.length + 96
    setPos({ top: up ? rect.top - 4 : rect.bottom + 4, right: window.innerWidth - rect.right, up })
  }, [open, actions.length])

  useEffect(() => {
    if (!open) return
    menuRef.current?.querySelector<HTMLButtonElement>('[role="menuitem"]')?.focus()
    const close = () => setOpen(false)
    const onPointer = (e: PointerEvent) => {
      if (!menuRef.current?.contains(e.target as Node) && !buttonRef.current?.contains(e.target as Node)) close()
    }
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        close()
        buttonRef.current?.focus()
      }
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
        e.preventDefault()
        const items = [...(menuRef.current?.querySelectorAll<HTMLButtonElement>('[role="menuitem"]') ?? [])]
        const i = items.indexOf(document.activeElement as HTMLButtonElement)
        items[(i + (e.key === 'ArrowDown' ? 1 : -1) + items.length) % items.length]?.focus()
      }
    }
    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    window.addEventListener('scroll', close, true)
    window.addEventListener('resize', close)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
      window.removeEventListener('scroll', close, true)
      window.removeEventListener('resize', close)
    }
  }, [open])

  return (
    <>
      <button
        ref={buttonRef}
        type="button"
        aria-label={label}
        title="Mais ações"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        onClick={() => setOpen((v) => !v)}
        className={`pressable flex size-9 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 ${
          variant === 'outline' ? `ring-1 ${open ? 'ring-slate-300' : 'ring-slate-200'}` : ''
        } ${open ? 'bg-slate-100 text-slate-900' : ''}`}
      >
        <DotsIcon className="size-5" />
      </button>
      {open &&
        pos &&
        createPortal(
          <div
            ref={menuRef}
            id={menuId}
            role="menu"
            aria-label={label}
            style={{ top: pos.top, right: pos.right }}
            className={`animate-menu fixed z-50 min-w-44 overflow-hidden rounded-xl bg-white py-1 shadow-lg ring-1 ring-slate-200 ${pos.up ? '-translate-y-full origin-bottom-right' : 'origin-top-right'}`}
          >
            {actions.map((action) => {
              const Icon = action.icon
              return (
                <button
                  key={action.label}
                  type="button"
                  role="menuitem"
                  onClick={() => {
                    setOpen(false)
                    action.onSelect()
                  }}
                  className={`flex min-h-11 w-full items-center gap-2.5 px-3.5 text-left text-sm font-medium outline-none ${
                    action.tone === 'danger' ? 'text-red-700 hover:bg-red-50 focus-visible:bg-red-50' : 'text-slate-800 hover:bg-slate-100 focus-visible:bg-slate-100'
                  }`}
                >
                  {Icon && <Icon className="size-4 shrink-0" />}
                  {action.label}
                </button>
              )
            })}
          </div>,
          document.body,
        )}
    </>
  )
}
