import type { Me } from '@/models/me'
import { api } from './api'

export const meService = {
  get: () => api.get<Me>('/me'),
}
