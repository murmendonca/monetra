import { Link, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '@/hooks/useAuth'
import { WorkspaceProvider } from '@/contexts/WorkspaceProvider'
import { useWorkspace } from '@/hooks/useWorkspace'

// No celular o menu cabe inteiro na largura (sem rolar de lado): por isso o rótulo curto.
const navItems = [
  { to: '/', label: 'Início', short: 'Início', match: '/', exact: true },
  { to: '/mes', label: 'Mês', short: 'Mês', match: '/mes' },
  { to: '/fixos', label: 'Fixos e parcelas', short: 'Fixos', match: '/fixos' },
  { to: '/cartoes', label: 'Cartões', short: 'Cartões', match: '/cartoes' },
  { to: '/espacos', label: 'Espaços', short: 'Espaços', match: '/espacos' },
]

function Header() {
  const { signOut } = useAuth()
  const { me, workspaces, active, setActiveId } = useWorkspace()
  const { pathname } = useLocation()

  return (
    <header className="sticky top-0 z-10 border-b border-slate-200 bg-white/95 backdrop-blur">
      <div className="mx-auto flex max-w-5xl items-center gap-3 px-4 py-3">
        <span className="text-lg font-bold tracking-tight text-brand-700">Monetra</span>

        <label className="sr-only" htmlFor="workspace-switcher">
          Espaço ativo
        </label>
        <select
          id="workspace-switcher"
          value={active.id}
          onChange={(e) => setActiveId(Number(e.target.value))}
          className="min-h-10 min-w-0 flex-1 truncate rounded-lg border border-slate-300 bg-white px-2 text-sm sm:max-w-56 sm:flex-none"
        >
          {workspaces.map((w) => (
            <option key={w.id} value={w.id}>
              {w.name}
            </option>
          ))}
        </select>

        <div className="ml-auto flex items-center gap-2">
          <span className="hidden text-sm text-slate-600 sm:inline">{me.displayName}</span>
          <button onClick={signOut} className="min-h-10 rounded-lg px-3 text-sm text-slate-700 hover:bg-slate-100">
            Sair
          </button>
        </div>
      </div>

      <nav className="mx-auto flex max-w-5xl px-2 sm:gap-1 sm:px-4" aria-label="Principal">
        {navItems.map((item) => {
          const isActive = item.exact ? pathname === item.match : pathname.startsWith(item.match)
          return (
            <Link
              key={item.to}
              to={item.to}
              aria-current={isActive ? 'page' : undefined}
              className={`flex-1 whitespace-nowrap border-b-2 px-1 py-2.5 text-center text-[13px] font-medium sm:flex-none sm:px-3 sm:py-2 sm:text-sm ${
                isActive ? 'border-brand-700 text-brand-800' : 'border-transparent text-slate-600 hover:text-slate-900'
              }`}
            >
              <span className="sm:hidden">{item.short}</span>
              <span className="hidden sm:inline">{item.label}</span>
            </Link>
          )
        })}
      </nav>
    </header>
  )
}

export function AppLayout() {
  return (
    <WorkspaceProvider>
      <div className="min-h-full">
        <Header />
        <main className="mx-auto max-w-5xl px-4 py-6">
          <Outlet />
        </main>
      </div>
    </WorkspaceProvider>
  )
}
