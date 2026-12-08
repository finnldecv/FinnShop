import type { components } from '@/api/generated/schema'

export type Order = components['schemas']['OrderDto']
export type OrderItem = components['schemas']['OrderItemDto']
export type ShippingAddress = components['schemas']['ShippingAddressDto']
export type PagedOrders = components['schemas']['PagedResultOfOrderDto']

/** The short reference shown to people instead of the full id. */
export function orderNumber(id: string) {
  return id.slice(0, 8).toUpperCase()
}
