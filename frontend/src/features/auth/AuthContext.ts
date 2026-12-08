import { createContext } from 'react'
import type { components } from '@/api/generated/schema'

export type User = components['schemas']['UserDto']

export interface AuthState {
  status: 'loading' | 'authenticated' | 'anonymous'
  user: User | null
}

export const AuthContext = createContext<AuthState | null>(null)
