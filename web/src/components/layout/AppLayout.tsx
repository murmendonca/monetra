import { Link, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '@/hooks/useAuth'
import { WorkspaceProvider } from '@/contexts/WorkspaceProvider'
import { useWorkspace } from '@/hooks/useWorkspace'

const navItems = [
  { to: '/', label: 'Mês', match: '/mes' },
  { to: '/fixos', label: 'Fixos e parcelas', match: '/fixos' },
  { to: '/cartoes', label: 'Cartões', match: '/cartoes' },
  { to: '/espacos', label: 'Espaços', match: '/espacos' },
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

      <nav className="mx-auto flex max-w-5xl gap-1 overflow-x-auto px-4" aria-label="Principal">
        {navItems.map((item) => {
          const isActive = pathname.startsWith(item.match)
          return (
            <Link
              key={item.to}
              to={item.to}
              aria-current={isActive ? 'page' : undefined}
              className={`shrink-0 whitespace-nowrap border-b-2 px-3 py-2 text-sm font-medium ${
                isActive ? 'border-brand-700 text-brand-800' : 'border-transparent text-slate-600 hover:text-slate-900'
              }`}
            >
              {item.label}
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
