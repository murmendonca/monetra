import { useContext } from 'react'
import { ToastContext } from '@/contexts/toastContext'

export function useToast() {
  const show = useContext(ToastContext)
  if (!show) throw new Error('useToast precisa estar dentro de ToastProvider')
  return show
}
