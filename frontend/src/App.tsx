import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router-dom'
import { Toaster } from '@/components/ui/sonner'
import { AuthProvider } from '@/features/auth/AuthProvider'
import { GuestCartMerger } from '@/features/cart/useMergeGuestCart'
import { queryClient } from '@/lib/queryClient'
import { router } from '@/routes'

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <GuestCartMerger />
        <RouterProvider router={router} />
        <Toaster theme="light" />
      </AuthProvider>
    </QueryClientProvider>
  )
}
