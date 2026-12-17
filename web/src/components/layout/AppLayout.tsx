import type { ComponentType, SVGProps } from 'react'
import { Logo, LogoMark } from '@/components/ui/Logo'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import type { MouseEvent } from 'react'
import { withViewTransition } from '@/lib/motion'
import { CalendarIcon, HomeIcon, LogoutIcon, SettingsIcon } from '@/components/ui/icons'
import { useAuth } from '@/hooks/useAuth'
import { ToastProvider } from '@/contexts/ToastProvider'
import { WorkspaceProvider } from '@/contexts/WorkspaceProvider'
import { useWorkspace } from '@/hooks/useWorkspace'
import { WorkspaceList, WorkspaceSwitcher } from './WorkspaceSwitcher'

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

/**
 * Trocar de tela pelo menu com transição suave (a página some e a nova aparece; cabeçalho e barra ficam parados).
 * Ctrl/⌘+clique e afins continuam abrindo em outra aba.
 */
function useNavTransition() {
  const navigate = useNavigate()
  const { pathname } = useLocation()
  return (e: MouseEvent<HTMLAnchorElement>, to: string) => {
    if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return
    e.preventDefault()
    if (pathname === to) return
    withViewTransition(() => navigate(to))
  }
}

function useIsActive() {
  const { pathname } = useLocation()
  return (item: NavItem) => (item.exact ? pathname === item.match : pathname.startsWith(item.match))
}

/** Desktop: menu fixo à esquerda, com a lista de espaços no topo e a conta embaixo. */
function Sidebar() {
  const { signOut } = useAuth()
  const { me } = useWorkspace()
  const isActive = useIsActive()
  const goTo = useNavTransition()
  const initial = me.displayName.trim().charAt(0).toUpperCase() || '?'

  return (
    <aside className="fixed inset-y-0 left-0 z-20 hidden w-60 flex-col border-r border-slate-200 bg-white px-3 pt-5 pb-3 lg:flex">
      <Link
        to="/"
        aria-label="Monetra, ir para o início"
        className="self-start rounded-lg px-2 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
      >
        <Logo size="sm" />
      </Link>

      <WorkspaceList className="mt-6" />

      <nav className="mt-4 flex flex-col gap-0.5" aria-label="Principal">
        {navItems.map((item) => {
          const on = isActive(item)
          const Icon = item.icon
          return (
            <Link
              key={item.to}
              to={item.to}
              onClick={(e) => goTo(e, item.to)}
              aria-current={on ? 'page' : undefined}
              className={`pressable group flex min-h-10 items-center gap-3 rounded-lg px-3 text-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 ${
                on ? 'bg-brand-50 font-semibold text-brand-800' : 'font-medium text-slate-600 hover:bg-slate-100 hover:text-slate-900'
              }`}
            >
              <Icon className={`size-[18px] shrink-0 ${on ? 'text-brand-700' : 'text-slate-400 group-hover:text-slate-500'}`} />
              {item.label}
            </Link>
          )
        })}
      </nav>

      <div className="mt-auto flex items-center gap-2.5 rounded-xl bg-slate-50 p-2 ring-1 ring-slate-100">
        <span className="flex size-8 shrink-0 items-center justify-center rounded-full bg-slate-900 text-sm font-semibold text-white" aria-hidden="true">
          {initial}
        </span>
        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium text-slate-900">{me.displayName}</span>
          <span className="block truncate text-xs text-slate-500" title={me.email}>
            {me.email}
          </span>
        </span>
        <button
          onClick={signOut}
          aria-label="Sair"
          title="Sair"
          className="flex size-9 shrink-0 items-center justify-center rounded-lg text-slate-500 transition-colors hover:bg-white hover:text-slate-900 hover:shadow-sm focus-visible:outline-2 focus-visible:outline-brand-600"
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
      {/* Altura fixa: a barra do mês gruda logo abaixo (top-[calc(3.75rem+1px)] na tela do mês). */}
      <div className="mx-auto flex h-15 max-w-6xl items-center gap-3 px-4">
        <Link to="/" aria-label="Monetra, ir para o início" className="shrink-0 rounded-lg">
          <LogoMark className="size-8" />
        </Link>
        <span className="h-6 w-px shrink-0 bg-slate-200" aria-hidden="true" />
        <WorkspaceSwitcher className="flex-1 sm:max-w-64 sm:flex-none" />
        <button
          onClick={signOut}
          aria-label="Sair"
          title="Sair"
          className="ml-auto flex size-10 shrink-0 items-center justify-center rounded-lg text-slate-500 hover:bg-slate-100 hover:text-slate-900"
        >
          <LogoutIcon className="size-5" />
        </button>
      </div>
    </header>
  )
}

function BottomNav() {
  const isActive = useIsActive()
  const goTo = useNavTransition()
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
            onClick={(e) => goTo(e, item.to)}
            aria-current={on ? 'page' : undefined}
            className={`pressable flex min-h-14 flex-col items-center justify-center gap-0.5 text-[11px] font-medium ${on ? 'text-brand-700' : 'text-slate-500'}`}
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
          {/* overflow-x-clip: o fundo da barra do mês passa das bordas da coluna; sem isso a página ficaria mais larga que a tela. */}
          <div className="overflow-x-clip lg:pl-60">
            <MobileHeader />
            <main className="[view-transition-name:page] mx-auto max-w-6xl px-4 pt-5 pb-[calc(5rem+env(safe-area-inset-bottom,0px))] sm:pt-6 lg:px-8 lg:pb-10">
              <Outlet />
            </main>
          </div>
          <BottomNav />
        </div>
      </ToastProvider>
    </WorkspaceProvider>
  )
}
