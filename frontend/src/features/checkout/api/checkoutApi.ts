import { useRef } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { SERVER_CART_KEY } from '@/features/cart/api/cartApi'
import { ORDERS_KEY } from '@/features/orders/api/ordersApi'
import type { Order } from '@/features/orders/types'
import { apiRequest } from '@/lib/api'
import type { CheckoutValues } from '../schemas'

/**
 * Creates the order. One Idempotency-Key is made per checkout attempt and
 * reused when the same submission is retried, so a double click or a retry
 * after a failure can never produce two orders. It is renewed only after an
 * order was placed.
 */
export function useCreateOrder() {
  const queryClient = useQueryClient()
  const key = useRef<string | null>(null)

  return useMutation({
    mutationFn: (values: CheckoutValues) => {
      key.current ??= crypto.randomUUID()
      return apiRequest<Order>('/api/orders', {
        method: 'POST',
        headers: { 'Idempotency-Key': key.current },
        body: {
          shippingAddress: {
            fullName: values.fullName,
            line1: values.line1,
            line2: values.line2 || null,
            city: values.city,
            postalCode: values.postalCode,
            country: values.country.toUpperCase(),
          },
          paymentToken: values.paymentToken,
        },
      })
    },
    onSuccess: (order) => {
      key.current = null
      queryClient.setQueryData([...ORDERS_KEY, 'detail', order.id], order)
      void queryClient.invalidateQueries({ queryKey: ORDERS_KEY })
      void queryClient.invalidateQueries({ queryKey: SERVER_CART_KEY })
    },
  })
}
