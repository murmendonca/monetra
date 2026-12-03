import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { categoryService } from '@/services/categoryService'

const key = (workspaceId: number) => ['workspaces', workspaceId, 'categories'] as const

export function useCategories(workspaceId: number) {
  return useQuery({ queryKey: key(workspaceId), queryFn: () => categoryService.list(workspaceId), staleTime: 5 * 60_000 })
}

export function useCategoryActions(workspaceId: number) {
  const queryClient = useQueryClient()
  const onSuccess = () => queryClient.invalidateQueries({ queryKey: key(workspaceId) })
  return {
    create: useMutation({ mutationFn: (name: string) => categoryService.create(workspaceId, name), onSuccess }),
    update: useMutation({
      mutationFn: ({ id, input }: { id: number; input: { name: string; active: boolean } }) => categoryService.update(workspaceId, id, input),
      onSuccess,
    }),
  }
}
