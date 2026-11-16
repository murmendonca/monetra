const STORAGE_KEY = 'monetra.activeWorkspaceId'

/** Espaço ativo lembrado neste navegador (conveniência por usuário; tudo funciona sem ele). */
export function readActiveWorkspaceId(): number | null {
  try {
    const value = Number(localStorage.getItem(STORAGE_KEY))
    return Number.isInteger(value) && value > 0 ? value : null
  } catch {
    return null
  }
}

export function writeActiveWorkspaceId(id: number) {
  try {
    localStorage.setItem(STORAGE_KEY, String(id))
  } catch {
    /* armazenamento indisponível: segue só em memória */
  }
}
