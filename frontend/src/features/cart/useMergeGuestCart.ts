import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'
import { toast } from 'sonner'
import { useAuth } from '@/features/auth/useAuth'
import { mergeGuestCart, SERVER_CART_KEY } from './api/cartApi'
import { clearGuestCart, readGuestCart } from './guestCartStorage'
import { useGuestLines } from './useGuestLines'

/**
 * When a user is signed in and local guest lines exist (after login, after
 * registration, or left over from an earlier visit), sends them to the server
 * cart, then clears local storage. Nothing is cleared if the merge fails.
 */
export function useMergeGuestCart() {
  const { status } = useAuth()
  const hasGuestLines = useGuestLines().length > 0
  const queryClient = useQueryClient()
  const merging = useRef(false)

  useEffect(() => {
    if (status !== 'authenticated' || !hasGuestLines || merging.current) return
    merging.current = true

    void (async () => {
      try {
        const lines = readGuestCart()
        if (lines.length === 0) return
        // An older fetch of the server cart must not land after the merge.
        await queryClient.cancelQueries({ queryKey: SERVER_CART_KEY })
        const cart = await mergeGuestCart(lines)
        queryClient.setQueryData(SERVER_CART_KEY, cart)
        clearGuestCart()
      } catch {
        toast.error('We could not add your saved cart items to your account.')
      } finally {
        merging.current = false
      }
    })()
  }, [status, hasGuestLines, queryClient])
}

/** Mount once, inside the auth and query providers. */
export function GuestCartMerger() {
  useMergeGuestCart()
  return null
}
