import { useQuery } from '@tanstack/react-query'
import { meService } from '@/services/meService'

export const meQueryKey = ['me'] as const

/** Dados do usuário logado. A primeira chamada também cria o perfil e o espaço "Pessoal". */
export function useMe(enabled = true) {
  return useQuery({ queryKey: meQueryKey, queryFn: meService.get, enabled })
}
