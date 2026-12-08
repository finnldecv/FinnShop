import type { components } from '@/api/generated/schema'

export type Product = components['schemas']['ProductDto']
export type Category = components['schemas']['CategoryDto']
export type PagedProducts = components['schemas']['PagedResultOfProductDto']

// The generated schema types the sort enum as a number, but the API binds the
// names from the query string.
export const SORT_OPTIONS = [
  { value: 'newest', label: 'Newest' },
  { value: 'priceAsc', label: 'Price: low to high' },
  { value: 'priceDesc', label: 'Price: high to low' },
  { value: 'name', label: 'Name' },
] as const

export type SortValue = (typeof SORT_OPTIONS)[number]['value']

export interface ProductListParams {
  search?: string
  category?: string
  sort?: SortValue
  page?: number
  pageSize?: number
}

export const PAGE_SIZE = 12

export function isSortValue(value: string | null): value is SortValue {
  return SORT_OPTIONS.some((option) => option.value === value)
}
