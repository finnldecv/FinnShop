import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiRequest } from '@/lib/api'
import type { Order, PagedOrders } from '../types'

export const ORDERS_KEY = ['orders'] as const

export function useOrders(page: number) {
  return useQuery({
    queryKey: [...ORDERS_KEY, 'list', page],
    queryFn: () =>
      apiRequest<PagedOrders>(`/api/orders${page > 1 ? `?page=${page}` : ''}`),
    placeholderData: keepPreviousData,
  })
}

export function useOrder(id: string | undefined) {
  return useQuery({
    queryKey: [...ORDERS_KEY, 'detail', id],
    queryFn: () => apiRequest<Order>(`/api/orders/${encodeURIComponent(id!)}`),
    enabled: !!id,
  })
}
