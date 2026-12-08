import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query'
import { useAuth } from '@/features/auth/useAuth'
import { ApiError, apiRequest } from '@/lib/api'
import {
  clearGuestCart,
  MAX_QUANTITY,
  readGuestCart,
  withAdded,
  withoutLine,
  withQuantity,
  writeGuestCart,
  type GuestCartLine,
} from '../guestCartStorage'
import { EMPTY_CART, type Cart } from '../types'
import { useGuestLines } from '../useGuestLines'

export const SERVER_CART_KEY = ['cart', 'server'] as const

/** The most a line can hold: the cart limit, or the stock when it is lower. */
export function maxQuantityFor(stock: number | string) {
  return Math.max(0, Math.min(MAX_QUANTITY, Number(stock)))
}

/** A readable message for a failed cart request. */
export function cartErrorMessage(error: unknown) {
  if (error instanceof ApiError) {
    const first = Object.values(error.fieldErrors).flat()[0]
    return first ?? error.message
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export interface CartView {
  cart: Cart | undefined
  isLoading: boolean
  isError: boolean
  refetch: () => void
}

/**
 * The cart for whoever is looking: the server cart when signed in, or a
 * server-priced preview of the local lines for a guest.
 */
export function useCart(): CartView {
  const { status } = useAuth()
  const lines = useGuestLines()

  const server = useQuery({
    queryKey: SERVER_CART_KEY,
    queryFn: () => apiRequest<Cart>('/api/cart'),
    enabled: status === 'authenticated',
  })

  const guest = useQuery({
    queryKey: ['cart', 'guest', lines],
    queryFn: async () => {
      try {
        return await apiRequest<Cart>('/api/cart/preview', {
          method: 'POST',
          body: lines,
          anonymous: true,
        })
      } catch (error) {
        // The server rejects lines it cannot price (for example a deleted
        // product). A cart that can never load is worse than an empty one.
        if (error instanceof ApiError && error.status === 400) {
          clearGuestCart()
          return EMPTY_CART
        }
        throw error
      }
    },
    enabled: status === 'anonymous' && lines.length > 0,
    placeholderData: keepPreviousData,
  })

  if (status === 'loading')
    return {
      cart: undefined,
      isLoading: true,
      isError: false,
      refetch: () => {},
    }

  if (status === 'authenticated')
    return {
      cart: server.data,
      isLoading: server.isPending,
      isError: server.isError,
      refetch: () => void server.refetch(),
    }

  if (lines.length === 0)
    return {
      cart: EMPTY_CART,
      isLoading: false,
      isError: false,
      refetch: () => {},
    }

  return {
    cart: guest.data,
    isLoading: guest.isPending,
    isError: guest.isError,
    refetch: () => void guest.refetch(),
  }
}

/**
 * Builds a cart mutation that calls the server when signed in and edits the
 * local lines for a guest.
 */
function useCartMutation<V>(options: {
  server: (variables: V) => Promise<Cart>
  guest: (variables: V, lines: GuestCartLine[]) => GuestCartLine[]
}) {
  const { status } = useAuth()
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (variables: V) => {
      if (status === 'authenticated') return options.server(variables)
      if (status === 'anonymous') {
        writeGuestCart(options.guest(variables, readGuestCart()))
        return null
      }
      throw new Error('Still checking your session. Try again in a moment.')
    },
    onSuccess: (cart) => {
      if (cart) queryClient.setQueryData(SERVER_CART_KEY, cart)
    },
  })
}

export interface AddToCartVariables {
  productId: string
  quantity: number
  /** Known stock, used to check a guest add (the server checks a signed-in add). */
  stockQuantity: number | string
}

export function useAddToCart() {
  return useCartMutation<AddToCartVariables>({
    server: ({ productId, quantity }) =>
      apiRequest<Cart>('/api/cart/items', {
        method: 'POST',
        body: { productId, quantity },
      }),
    guest: ({ productId, quantity, stockQuantity }, lines) => {
      const inCart =
        lines.find((l) => l.productId === productId.toLowerCase())?.quantity ??
        0
      const limit = maxQuantityFor(stockQuantity)
      if (inCart + quantity > limit)
        throw new Error(
          inCart >= limit
            ? `You already have the most available (${limit}) in your cart.`
            : `Only ${limit} available.`,
        )
      return withAdded(lines, productId, quantity)
    },
  })
}

export function useUpdateCartItem() {
  return useCartMutation<{ productId: string; quantity: number }>({
    server: ({ productId, quantity }) =>
      apiRequest<Cart>(`/api/cart/items/${productId}`, {
        method: 'PUT',
        body: { quantity },
      }),
    guest: ({ productId, quantity }, lines) =>
      withQuantity(lines, productId, quantity),
  })
}

export function useRemoveCartItem() {
  return useCartMutation<{ productId: string }>({
    server: ({ productId }) =>
      apiRequest<Cart>(`/api/cart/items/${productId}`, { method: 'DELETE' }),
    guest: ({ productId }, lines) => withoutLine(lines, productId),
  })
}

export function useClearCart() {
  return useCartMutation<void>({
    server: () => apiRequest<Cart>('/api/cart', { method: 'DELETE' }),
    guest: () => [],
  })
}

/** Sends the guest lines to the server cart once the user is signed in. */
export function mergeGuestCart(lines: GuestCartLine[]) {
  return apiRequest<Cart>('/api/cart/merge', { method: 'POST', body: lines })
}
