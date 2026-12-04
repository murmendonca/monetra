import { useMutation, useQueryClient } from '@tanstack/react-query'
import { importService } from '@/services/importService'

export function useSpreadsheetImport(workspaceId: number) {
  const queryClient = useQueryClient()
  return {
    preview: useMutation({ mutationFn: (file: File) => importService.preview(workspaceId, file) }),
    run: useMutation({
      mutationFn: ({ file, ...options }: { file: File; replace: boolean; onlyUntilCurrentMonth: boolean }) => importService.run(workspaceId, file, options),
      // Meses, painel e grupos (um grupo excluído volta a existir) mudam.
      onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workspaces', workspaceId] }),
    }),
  }
}
