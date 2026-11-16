import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '@/hooks/useAuth'

export function RequireAuth() {
  const { session, loading } = useAuth()
  const location = useLocation()

  if (loading) return null
  if (!session) return <Navigate to="/entrar" replace state={{ from: location.pathname }} />

  return <Outlet />
}

export function RedirectIfAuthenticated() {
  const { session, loading } = useAuth()
  const location = useLocation()

  if (loading) return null
  if (session) return <Navigate to={(location.state as { from?: string } | null)?.from ?? '/'} replace />

  return <Outlet />
}
