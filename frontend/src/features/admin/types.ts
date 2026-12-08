import type { components } from '@/api/generated/schema'

export type AdminOrder = components['schemas']['AdminOrderDto']
export type PagedAdminOrders =
  components['schemas']['PagedResultOfAdminOrderDto']
export type AdminProduct = components['schemas']['ProductDto']
export type PagedAdminProducts =
  components['schemas']['PagedResultOfProductDto']

/** The generated schema types the status enum as a number; the API uses names. */
export const ORDER_STATUSES = [
  'Pending',
  'Paid',
  'Shipped',
  'Delivered',
  'Cancelled',
] as const
export type OrderStatusName = (typeof ORDER_STATUSES)[number]

export function isOrderStatus(value: string | null): value is OrderStatusName {
  return ORDER_STATUSES.some((status) => status === value)
}

/**
 * Mirrors `Order.CanTransition` on the server: Paid to Shipped to Delivered,
 * and Pending or Paid to Cancelled. The server stays the authority.
 */
const NEXT_STATUSES: Record<OrderStatusName, readonly OrderStatusName[]> = {
  Pending: ['Cancelled'],
  Paid: ['Shipped', 'Cancelled'],
  Shipped: ['Delivered'],
  Delivered: [],
  Cancelled: [],
}

export function nextStatuses(status: string): readonly OrderStatusName[] {
  return isOrderStatus(status) ? NEXT_STATUSES[status] : []
}
