import { api } from './api'

export interface PushConfig {
  publicKey: string | null
}

export interface PushSubscriptionInput {
  endpoint: string
  p256dh: string
  auth: string
}

export const pushService = {
  config: () => api.get<PushConfig>('/push/config'),
  save: (input: PushSubscriptionInput) => api.put<void>('/push/subscription', input),
  remove: (endpoint: string) => api.post<void>('/push/subscription/delete', { endpoint }),
}
