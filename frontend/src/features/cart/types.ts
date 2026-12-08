import type { components } from '@/api/generated/schema'

export type Cart = components['schemas']['CartDto']
export type CartItem = components['schemas']['CartItemDto']

export const EMPTY_CART: Cart = { items: [], subtotal: 0, itemCount: 0 }
