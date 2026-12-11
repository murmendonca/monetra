import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Dialog } from '@/components/ui/Dialog'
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
 * Menu lateral (desktop): todos os espaços já à vista, um clique troca. O ativo ganha o mesmo verde da página ativa no menu e mostra
 * o papel e quantas pessoas; a engrenagem leva para criar, renomear e compartilhar.
 */
export function WorkspaceList({ className = '' }: { className?: string }) {
  const { workspaces, active, setActiveId } = useWorkspace()

  return (
    <section aria-labelledby="workspaces-title" className={`border-b border-slate-100 pb-4 ${className}`}>
      <div className="flex items-center justify-between px-2">
        <h2 id="workspaces-title" className="text-xs font-medium text-slate-500">
          Espaços
        </h2>
        <Link
          to="/configuracoes#espacos"
          aria-label="Gerenciar espaços"
          title="Gerenciar espaços"
          className="-mr-1 flex size-8 items-center justify-center rounded-lg text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-700 focus-visible:outline-2 focus-visible:outline-brand-600"
        >
          <SettingsIcon className="size-4" />
        </Link>
      </div>
      <ul className="mt-1 max-h-64 space-y-0.5 overflow-y-auto">
        {workspaces.map((w) => {
          const on = w.id === active.id
          return (
            <li key={w.id}>
              <button
                type="button"
                onClick={() => !on && setActiveId(w.id)}
                aria-current={on ? 'true' : undefined}
                title={on ? undefined : `Trocar para ${w.name}`}
                className={`flex w-full min-w-0 items-center gap-2.5 rounded-xl p-1.5 text-left transition-[background-color,box-shadow] duration-200 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 ${
                  on ? 'cursor-default bg-brand-50' : 'hover:bg-slate-100'
                }`}
              >
                <WorkspaceMonogram workspace={w} size={on ? 'md' : 'sm'} />
                <span className="min-w-0 flex-1">
                  <span className={`block truncate text-sm ${on ? 'font-semibold text-brand-800' : 'font-medium text-slate-600'}`}>{w.name}</span>
                  {on && <span className="block truncate text-xs text-brand-700/80">{describe(w)}</span>}
                </span>
                {on && <CheckIcon className="mr-1 size-4 shrink-0 animate-pop text-brand-700" />}
              </button>
            </li>
          )
        })}
      </ul>
    </section>
  )
}

/**
 * Cabeçalho do celular: o espaço ativo num botão; tocar abre uma folha de baixo com todos os espaços em linhas
 * grandes, fáceis de acertar com o polegar. Um toque troca e fecha.
 */
export function WorkspaceSwitcher({ className = '' }: { className?: string }) {
  const { workspaces, active, setActiveId } = useWorkspace()
  const [open, setOpen] = useState(false)

  function choose(w: Workspace) {
    if (w.id !== active.id) setActiveId(w.id)
    setOpen(false)
  }

  return (
    <div className={`min-w-0 ${className}`}>
      <button
        type="button"
        onClick={() => setOpen(true)}
        aria-haspopup="dialog"
        aria-label={`Espaço ativo: ${active.name}. Trocar de espaço`}
        className="group flex min-h-10 w-full min-w-0 items-center gap-2.5 rounded-xl px-1.5 text-left transition-colors hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
      >
        <WorkspaceMonogram workspace={active} size="sm" />
        <span className="block min-w-0 flex-1 truncate text-sm font-semibold text-slate-900">{active.name}</span>
        <ChevronDownIcon className="size-4 shrink-0 text-slate-400 group-hover:text-slate-600" />
      </button>

      <Dialog open={open} title="Trocar de espaço" onClose={() => setOpen(false)}>
        <ul className="-mx-2 space-y-1">
          {workspaces.map((w) => {
            const on = w.id === active.id
            return (
              <li key={w.id}>
                <button
                  type="button"
                  onClick={() => choose(w)}
                  aria-current={on ? 'true' : undefined}
                  className={`flex min-h-14 w-full min-w-0 items-center gap-3 rounded-xl px-2 py-2 text-left transition-colors active:scale-[0.99] ${
                    on ? 'bg-brand-50 ring-1 ring-brand-200' : 'hover:bg-slate-50 active:bg-slate-100'
                  }`}
                >
                  <WorkspaceMonogram workspace={w} />
                  <span className="min-w-0 flex-1">
                    <span className={`block truncate ${on ? 'font-semibold text-brand-900' : 'font-medium text-slate-900'}`}>{w.name}</span>
                    <span className="block truncate text-xs text-slate-500">{describe(w)}</span>
                  </span>
                  {on && <CheckIcon className="size-5 shrink-0 text-brand-700" />}
                </button>
              </li>
            )
          })}
        </ul>
        <Link
          to="/configuracoes#espacos"
          onClick={() => setOpen(false)}
          className="mt-3 flex min-h-12 items-center justify-center gap-2 rounded-xl text-sm font-medium text-slate-600 ring-1 ring-slate-200 transition-colors hover:bg-slate-50 hover:text-slate-900"
        >
          <SettingsIcon className="size-4 text-slate-400" />
          Gerenciar espaços
        </Link>
      </Dialog>
    </div>
  )
}
