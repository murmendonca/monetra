import { keepPreviousData, useQuery } from '@tanstack/react-query'
import type { Period } from '@/models/dashboard'
import { dashboardService } from '@/services/dashboardService'

export function useDashboard(workspaceId: number, period: Period) {
  return useQuery({
    queryKey: ['workspaces', workspaceId, 'dashboard', period],
    queryFn: () => dashboardService.get(workspaceId, period),
    // Ao trocar o período, os gráficos antigos ficam na tela até os novos chegarem (sem piscar).
    placeholderData: keepPreviousData,
  })
}

export function useInstallmentOutlook(workspaceId: number) {
  return useQuery({
    queryKey: ['workspaces', workspaceId, 'dashboard', 'installments'],
    queryFn: () => dashboardService.installments(workspaceId),
  })
}
