import type { ComponentType, SVGProps } from 'react'
import { Logo } from '@/components/ui/Logo'
import { Link, Outlet, useLocation } from 'react-router-dom'
import { CalendarIcon, HomeIcon, LogoutIcon, SettingsIcon } from '@/components/ui/icons'
import { useAuth } from '@/hooks/useAuth'
import { ToastProvider } from '@/contexts/ToastProvider'
import { WorkspaceProvider } from '@/contexts/WorkspaceProvider'
import { useWorkspace } from '@/hooks/useWorkspace'
import { workspaceRoleLabel } from '@/models/workspace'

interface NavItem {
  to: string
  label: string
  /** Rótulo da barra inferior do celular. */
  short: string
  match: string
  exact?: boolean
  icon: ComponentType<SVGProps<SVGSVGElement>>
}

const navItems: NavItem[] = [
  { to: '/', label: 'Início', short: 'Início', match: '/', exact: true, icon: HomeIcon },
  { to: '/mes', label: 'Mês', short: 'Mês', match: '/mes', icon: CalendarIcon },
  { to: '/configuracoes', label: 'Configurações', short: 'Configurações', match: '/configuracoes', icon: SettingsIcon },
]

function useIsActive() {
  const { pathname } = useLocation()
  return (item: NavItem) => (item.exact ? pathname === item.match : pathname.startsWith(item.match))
}

function WorkspaceSwitcher({ id, className = '' }: { id: string; className?: string }) {
  const { workspaces, active, setActiveId } = useWorkspace()
  return (
    <>
      <label className="sr-only" htmlFor={id}>
        Espaço ativo
      </label>
      <select
        id={id}
        value={active.id}
        onChange={(e) => setActiveId(Number(e.target.value))}
        className={`min-h-10 min-w-0 truncate rounded-lg border border-slate-300 bg-white px-2.5 text-sm font-medium text-slate-900 ${className}`}
      >
        {workspaces.map((w) => (
          <option key={w.id} value={w.id}>
            {w.name}
          </option>
        ))}
      </select>
    </>
  )
}

/** Desktop: menu fixo à esquerda, com o espaço ativo no topo e a conta embaixo. */
function Sidebar() {
  const { signOut } = useAuth()
  const { me, active } = useWorkspace()
  const isActive = useIsActive()
  const initial = me.displayName.trim().charAt(0).toUpperCase() || '?'

  return (
    <aside className="fixed inset-y-0 left-0 z-20 hidden w-60 flex-col border-r border-slate-200 bg-white px-3 py-5 lg:flex">
      <Logo size="sm" className="px-3" />

      <div className="mt-5 px-1">
        <WorkspaceSwitcher id="workspace-switcher-side" className="w-full" />
        <p className="mt-1 px-1.5 text-xs text-slate-500">Você é {workspaceRoleLabel[active.role].toLowerCase()}</p>
      </div>

      <nav className="mt-5 flex flex-col gap-0.5" aria-label="Principal">
        {navItems.map((item) => {
          const on = isActive(item)
          const Icon = item.icon
          return (
            <Link
              key={item.to}
              to={item.to}
              aria-current={on ? 'page' : undefined}
              className={`flex min-h-10 items-center gap-3 rounded-lg px-3 text-sm font-medium transition-colors ${
                on ? 'bg-brand-50 text-brand-800' : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
              }`}
            >
              <Icon className={`size-[18px] shrink-0 ${on ? 'text-brand-700' : 'text-slate-400'}`} />
              {item.label}
            </Link>
          )
        })}
      </nav>

      <div className="mt-auto flex items-center gap-2.5 border-t border-slate-100 px-2 pt-4">
        <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-brand-100 text-sm font-bold text-brand-800" aria-hidden="true">
          {initial}
        </span>
        <span className="min-w-0 flex-1 truncate text-sm text-slate-700">{me.displayName}</span>
        <button
          onClick={signOut}
          aria-label="Sair"
          title="Sair"
          className="flex size-9 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900"
        >
          <LogoutIcon className="size-[18px]" />
        </button>
      </div>
    </aside>
  )
}

/** Celular e tablet: cabeçalho enxuto em cima e navegação na barra de baixo, ao alcance do polegar. */
function MobileHeader() {
  const { signOut } = useAuth()
  return (
    <header className="sticky top-0 z-10 border-b border-slate-200 bg-white/95 backdrop-blur lg:hidden">
      <div className="mx-auto flex max-w-6xl items-center gap-3 px-4 py-2.5">
        <Logo size="sm" className="shrink-0" />
        <WorkspaceSwitcher id="workspace-switcher-top" className="flex-1 sm:max-w-56 sm:flex-none" />
        <button onClick={signOut} className="ml-auto min-h-10 shrink-0 rounded-lg px-3 text-sm text-slate-700 hover:bg-slate-100">
          Sair
        </button>
      </div>
    </header>
  )
}

function BottomNav() {
  const isActive = useIsActive()
  return (
    <nav
      aria-label="Principal"
      className="fixed inset-x-0 bottom-0 z-20 grid grid-cols-3 border-t border-slate-200 bg-white/95 pb-[env(safe-area-inset-bottom,0px)] backdrop-blur lg:hidden"
    >
      {navItems.map((item) => {
        const on = isActive(item)
        const Icon = item.icon
        return (
          <Link
            key={item.to}
            to={item.to}
            aria-current={on ? 'page' : undefined}
            className={`flex min-h-14 flex-col items-center justify-center gap-0.5 text-[11px] font-medium ${on ? 'text-brand-700' : 'text-slate-500'}`}
          >
            <Icon className="size-5" />
            {item.short}
          </Link>
        )
      })}
    </nav>
  )
}

export function AppLayout() {
  return (
    <WorkspaceProvider>
      <ToastProvider>
        <div className="min-h-full">
          <Sidebar />
          <div className="lg:pl-60">
            <MobileHeader />
            <main className="mx-auto max-w-6xl px-4 pt-5 pb-[calc(5rem+env(safe-area-inset-bottom,0px))] sm:pt-6 lg:px-8 lg:pb-10">
              <Outlet />
            </main>
          </div>
          <BottomNav />
        </div>
      </ToastProvider>
    </WorkspaceProvider>
  )
}
