import { Navigate, Route, Routes } from 'react-router-dom'
import { AppLayout } from '@/components/layout/AppLayout'
import { RedirectIfAuthenticated, RequireAuth } from '@/guards/RequireAuth'
import { LoginPage } from '@/pages/auth/LoginPage'
import { SignUpPage } from '@/pages/auth/SignUpPage'
import { CurrentMonthRedirect, MonthPage } from '@/pages/month/MonthPage'
import { CardsPage } from '@/pages/cards/CardsPage'
import { DashboardPage } from '@/pages/dashboard/DashboardPage'
import { InvitePage } from '@/pages/invite/InvitePage'
import { TemplatesPage } from '@/pages/templates/TemplatesPage'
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
          <Route path="/fixos" element={<TemplatesPage />} />
          <Route path="/cartoes" element={<CardsPage />} />
          <Route path="/espacos" element={<WorkspacesPage />} />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
