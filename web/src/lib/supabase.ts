import { createClient } from '@supabase/supabase-js'
import { env } from '@/config/env'

// Usado só para autenticação. Os dados financeiros vêm sempre da API .NET.
export const supabase = createClient(env.supabaseUrl, env.supabasePublishableKey, {
  auth: { persistSession: true, autoRefreshToken: true, detectSessionInUrl: true },
})
