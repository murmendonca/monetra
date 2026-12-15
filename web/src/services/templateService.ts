import type { InstallmentPlan, Recurrence, TemplateData } from '@/models/templates'
import { api } from './api'

/** Mês a partir do qual as parcelas/lançamentos pendentes são atualizados (padrão: o mês atual). */
type FromMonth = { fromYear?: number; fromMonth?: number }

const base = (workspaceId: number) => `/workspaces/${workspaceId}`

export const templateService = {
  recurrences: (workspaceId: number) => api.get<Recurrence[]>(`${base(workspaceId)}/recurrences`),

  createRecurrence: (workspaceId: number, data: TemplateData & { startYear: number; startMonth: number; months?: number | null }) =>
    api.post<Recurrence>(`${base(workspaceId)}/recurrences`, data),

  updateRecurrence: (workspaceId: number, id: number, data: TemplateData & { applyToPendingEntries: boolean } & FromMonth) =>
    api.put<Recurrence>(`${base(workspaceId)}/recurrences/${id}`, data),

  endRecurrence: (workspaceId: number, id: number, lastYear: number, lastMonth: number) => api.post<void>(`${base(workspaceId)}/recurrences/${id}/end`, { lastYear, lastMonth }),

  plans: (workspaceId: number) => api.get<InstallmentPlan[]>(`${base(workspaceId)}/installment-plans`),

  createPlan: (
    workspaceId: number,
    data: Omit<TemplateData, 'amount'> & {
      installmentAmount: number
      installmentAmounts?: number[]
      totalInstallments: number
      firstInstallmentNumber: number
      firstYear: number
      firstMonth: number
    },
  ) => api.post<InstallmentPlan>(`${base(workspaceId)}/installment-plans`, data),

  updatePlan: (
    workspaceId: number,
    id: number,
    data: Omit<TemplateData, 'amount'> & {
      installmentAmount: number
      /** Valor de cada parcela (com o total novo). Sem ele não mexe nos valores; vazio volta a ter um valor só. */
      installmentAmounts?: number[]
      applyToPendingEntries: boolean
      totalInstallments?: number
    } & FromMonth,
  ) => api.put<InstallmentPlan>(`${base(workspaceId)}/installment-plans/${id}`, data),

  endPlan: (workspaceId: number, id: number, lastYear: number, lastMonth: number) => api.post<void>(`${base(workspaceId)}/installment-plans/${id}/end`, { lastYear, lastMonth }),
}
