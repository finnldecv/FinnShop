import { useMutation, useQueryClient } from '@tanstack/react-query'
import { apiRequest, setSession, type AuthResponse } from '@/lib/api'
import type { components } from '@/api/generated/schema'

type LoginRequest = components['schemas']['LoginRequest']
type RegisterRequest = components['schemas']['RegisterRequest']

export function useLoginMutation() {
  return useMutation({
    mutationFn: (body: LoginRequest) =>
      apiRequest<AuthResponse>('/api/auth/login', {
        method: 'POST',
        body,
        anonymous: true,
      }),
    onSuccess: setSession,
  })
}

export function useRegisterMutation() {
  return useMutation({
    mutationFn: (body: RegisterRequest) =>
      apiRequest<AuthResponse>('/api/auth/register', {
        method: 'POST',
        body,
        anonymous: true,
      }),
    onSuccess: setSession,
  })
}

export function useLogoutMutation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () =>
      apiRequest('/api/auth/logout', { method: 'POST', anonymous: true }),
    onSettled: () => {
      setSession(null)
      queryClient.clear()
    },
  })
}
