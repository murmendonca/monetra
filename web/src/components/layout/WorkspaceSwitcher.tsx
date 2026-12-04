import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react'
import { Link } from 'react-router-dom'
import { CheckIcon, ChevronDownIcon, SettingsIcon } from '@/components/ui/icons'
import { useWorkspace } from '@/hooks/useWorkspace'
import { workspaceRoleLabel, type Workspace } from '@/models/workspace'

/** Cores dos monogramas: fixas por espaço (pelo id), para cada um ser reconhecido de relance. */
const tints = [
  'bg-brand-100 text-brand-800',
  'bg-sky-100 text-sky-800',
  'bg-violet-100 text-violet-800',
  'bg-amber-100 text-amber-900',
  'bg-rose-100 text-rose-800',
  'bg-lime-100 text-lime-900',
]

function initials(name: string) {
  const words = name.trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return '?'
  const letters = words.length === 1 ? words[0].slice(0, 2) : words[0][0] + words[1][0]
  return letters.toUpperCase()
}

export function WorkspaceMonogram({ workspace, size = 'md' }: { workspace: Workspace; size?: 'sm' | 'md' }) {
  return (
    <span
      aria-hidden="true"
      className={`flex shrink-0 items-center justify-center rounded-lg font-bold tracking-tight ${tints[workspace.id % tints.length]} ${
        size === 'sm' ? 'size-7 text-[11px]' : 'size-9 text-xs'
      }`}
    >
      {initials(workspace.name)}
    </span>
  )
}

function describe(w: Workspace) {
  const people = w.memberCount <= 1 ? 'só você' : `${w.memberCount} pessoas`
  return `${workspaceRoleLabel[w.role]} · ${people}`
}

/**
 * Troca o espaço ativo. Mostra o espaço atual (monograma, nome, papel) e abre uma lista com os demais
 * e o atalho para gerenciar. `compact` é a versão do cabeçalho do celular: só monograma e nome.
 */
export function WorkspaceSwitcher({ compact = false, className = '' }: { compact?: boolean; className?: string }) {
  const { workspaces, active, setActiveId } = useWorkspace()
  const [open, setOpen] = useState(false)
  const [highlight, setHighlight] = useState(0)
  const rootRef = useRef<HTMLDivElement>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const listRef = useRef<HTMLUListElement>(null)
  const listId = useId()

  useEffect(() => {
    if (!open) return
    const onPointer = (e: PointerEvent) => {
      if (!rootRef.current?.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('pointerdown', onPointer)
    return () => document.removeEventListener('pointerdown', onPointer)
  }, [open])

  useEffect(() => {
    if (open) listRef.current?.focus()
  }, [open])

  function toggle() {
    setHighlight(Math.max(0, workspaces.findIndex((w) => w.id === active.id)))
    setOpen((v) => !v)
  }

  function choose(w: Workspace) {
    setActiveId(w.id)
    setOpen(false)
    buttonRef.current?.focus()
  }

  function onListKey(e: KeyboardEvent<HTMLUListElement>) {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault()
      const step = e.key === 'ArrowDown' ? 1 : -1
      setHighlight((i) => (i + step + workspaces.length) % workspaces.length)
    } else if (e.key === 'Home' || e.key === 'End') {
      e.preventDefault()
      setHighlight(e.key === 'Home' ? 0 : workspaces.length - 1)
    } else if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault()
      const w = workspaces[highlight]
      if (w) choose(w)
    } else if (e.key === 'Escape' || e.key === 'Tab') {
      setOpen(false)
      if (e.key === 'Escape') buttonRef.current?.focus()
    }
  }

  return (
    <div ref={rootRef} className={`relative min-w-0 ${className}`}>
      <button
        ref={buttonRef}
        type="button"
        onClick={toggle}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={open ? listId : undefined}
        aria-label={`Espaço ativo: ${active.name}. Trocar de espaço`}
        className={`group flex w-full min-w-0 items-center gap-2.5 rounded-xl text-left transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 ${
          compact
            ? 'min-h-10 px-1.5 hover:bg-slate-100'
            : `p-2 ring-1 ${open ? 'bg-slate-50 ring-slate-300' : 'bg-white ring-slate-200 hover:bg-slate-50 hover:ring-slate-300'}`
        }`}
      >
        <WorkspaceMonogram workspace={active} size={compact ? 'sm' : 'md'} />
        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-semibold text-slate-900">{active.name}</span>
          {!compact && <span className="block truncate text-xs text-slate-500">{describe(active)}</span>}
        </span>
        <ChevronDownIcon className={`size-4 shrink-0 text-slate-400 transition-transform duration-200 group-hover:text-slate-600 ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div
          className={`absolute z-30 mt-1.5 overflow-hidden rounded-xl bg-white shadow-lg shadow-slate-900/10 ring-1 ring-slate-200 ${
            compact ? 'left-0 w-72 max-w-[calc(100vw-2rem)]' : 'inset-x-0'
          }`}
        >
          <p className="px-3 pt-2.5 pb-1 text-xs font-medium text-slate-500">Seus espaços</p>
          <ul
            ref={listRef}
            id={listId}
            role="listbox"
            tabIndex={-1}
            aria-label="Espaços"
            aria-activedescendant={`${listId}-${highlight}`}
            onKeyDown={onListKey}
            className="max-h-72 overflow-y-auto px-1.5 pb-1.5 outline-none"
          >
            {workspaces.map((w, i) => {
              const selected = w.id === active.id
              return (
                <li
                  key={w.id}
                  id={`${listId}-${i}`}
                  role="option"
                  aria-selected={selected}
                  onClick={() => choose(w)}
                  onPointerMove={() => setHighlight(i)}
                  className={`flex min-h-11 cursor-pointer items-center gap-2.5 rounded-lg px-1.5 py-1.5 ${i === highlight ? 'bg-slate-100' : ''}`}
                >
                  <WorkspaceMonogram workspace={w} size="sm" />
                  <span className="min-w-0 flex-1">
                    <span className={`block truncate text-sm ${selected ? 'font-semibold text-slate-900' : 'font-medium text-slate-700'}`}>{w.name}</span>
                    <span className="block truncate text-xs text-slate-500">{describe(w)}</span>
                  </span>
                  {selected && <CheckIcon className="size-4 shrink-0 text-brand-700" />}
                </li>
              )
            })}
          </ul>
          <Link
            to="/configuracoes#espacos"
            onClick={() => setOpen(false)}
            className="flex min-h-11 items-center gap-2.5 border-t border-slate-100 px-3 text-sm font-medium text-slate-700 transition-colors hover:bg-slate-50 hover:text-slate-900"
          >
            <SettingsIcon className="size-4 text-slate-400" />
            Gerenciar espaços
          </Link>
        </div>
      )}
    </div>
  )
}
