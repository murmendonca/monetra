import type { Dashboard, InstallmentOutlook, Period } from '@/models/dashboard'
import { api } from './api'

export const dashboardService = {
  get: (workspaceId: number, period: Period) =>
    api.get<Dashboard>(
      `/workspaces/${workspaceId}/dashboard?fromYear=${period.fromYear}&fromMonth=${period.fromMonth}&toYear=${period.toYear}&toMonth=${period.toMonth}`,
    ),

  installments: (workspaceId: number) => api.get<InstallmentOutlook>(`/workspaces/${workspaceId}/dashboard/installments`),
}
