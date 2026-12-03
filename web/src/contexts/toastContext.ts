import { createContext } from 'react'

export interface ToastOptions {
  message: string
  /** Botão do aviso (ex.: "Desfazer"). Clicar cancela o onExpire. */
  action?: { label: string; onClick: () => void }
  /** Roda quando o aviso some sem o botão ser clicado (tempo esgotado, outro aviso ou saída da página). */
  onExpire?: () => void
  /** Em ms; padrão 5000. */
  duration?: number
}

export const ToastContext = createContext<((toast: ToastOptions) => void) | null>(null)
