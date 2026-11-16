import { useMemo, useState, type ReactNode } from 'react'
import { useMe } from '@/hooks/useMe'
import { WorkspaceContext, type WorkspaceContextValue } from './workspaceContext'

const STORAGE_KEY = 'monetra.activeWorkspaceId'

function readStoredId(): number | null {
  try {
    const value = Number(localStorage.getItem(STORAGE_KEY))
    return Number.isInteger(value) && value > 0 ? value : null
  } catch {
    return null
  }
}

/** Carrega o usuário (/me) e mantém o espaço ativo escolhido no topo do site. */
export function WorkspaceProvider({ children }: { children: ReactNode }) {
  const { data: me, isLoading, error, refetch } = useMe()
  const [activeId, setActiveIdState] = useState<number | null>(readStoredId)

  const value = useMemo<WorkspaceContextValue | null>(() => {
    if (!me || me.workspaces.length === 0) return null
    const active = me.workspaces.find((w) => w.id === activeId) ?? me.workspaces[0]
    return {
      me,
      workspaces: me.workspaces,
      active,
      setActiveId(id) {
        setActiveIdState(id)
        try {
          localStorage.setItem(STORAGE_KEY, String(id))
        } catch {
          /* armazenamento indisponível: segue só em memória */
        }
      },
    }
  }, [me, activeId])

  if (isLoading) return <FullScreenMessage>Carregando…</FullScreenMessage>

  if (error || !value)
    return (
      <FullScreenMessage>
        <p>Não foi possível carregar seus dados.</p>
        <button className="mt-3 text-brand-700 underline" onClick={() => refetch()}>
          Tentar novamente
        </button>
      </FullScreenMessage>
    )

  return <WorkspaceContext.Provider value={value}>{children}</WorkspaceContext.Provider>
}

function FullScreenMessage({ children }: { children: ReactNode }) {
  return <div className="flex min-h-full flex-col items-center justify-center p-6 text-slate-600">{children}</div>
}
