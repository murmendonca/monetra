import { groupColor } from '@/lib/groupColor'

/** Marcador de cor do grupo: a mesma cor na lista do mês e no Início. */
export function GroupDot({ groupId, size = 'md' }: { groupId: number; size?: 'sm' | 'md' }) {
  return <span aria-hidden="true" className={`inline-block shrink-0 rounded-full ${size === 'sm' ? 'size-2' : 'size-2.5'}`} style={{ backgroundColor: groupColor(groupId) }} />
}
