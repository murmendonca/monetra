import { useContext } from 'react'
import { WorkspaceContext } from '@/contexts/workspaceContext'

export function useWorkspace() {
  const context = useContext(WorkspaceContext)
  if (!context) throw new Error('useWorkspace deve ser usado dentro de WorkspaceProvider')
  return context
}
