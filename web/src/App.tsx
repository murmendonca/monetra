import { Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from '@/components/layout/AppLayout'
import { RedirectIfAuthenticated, RequireAuth } from '@/guards/RequireAuth'
import { LoginPage } from '@/pages/auth/LoginPage'
import { SignUpPage } from '@/pages/auth/SignUpPage'
import { CurrentMonthRedirect, MonthPage } from '@/pages/month/MonthPage'
import { DashboardPage } from '@/pages/dashboard/DashboardPage'
import { InvitePage } from '@/pages/invite/InvitePage'
import { WorkspacesPage } from '@/pages/workspaces/WorkspacesPage'

export default function App() {
  return (
    <Routes>
      <Route path="/convite/:token" element={<InvitePage />} />

      <Route element={<RedirectIfAuthenticated />}>
        <Route path="/entrar" element={<LoginPage />} />
        <Route path="/cadastro" element={<SignUpPage />} />
      </Route>

      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<DashboardPage />} />
          <Route path="/mes" element={<CurrentMonthRedirect />} />
          <Route path="/mes/:year/:month" element={<MonthPage />} />
          {/* Endereços antigos: fixos e parcelas abrem no Início; cartões ficam em Configurações. */}
          <Route path="/fixos" element={<Navigate to="/?fixos=1" replace />} />
          <Route path="/cartoes" element={<Navigate to="/configuracoes#cartoes" replace />} />
          <Route path="/configuracoes" element={<WorkspacesPage />} />
          <Route path="/espacos" element={<Navigate to="/configuracoes" replace />} />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
