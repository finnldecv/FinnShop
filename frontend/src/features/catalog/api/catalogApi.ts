import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiRequest } from '@/lib/api'
import type {
  Category,
  PagedProducts,
  Product,
  ProductListParams,
} from '../types'

const CATALOG_STALE_MS = 60_000

function toQueryString(params: ProductListParams) {
  const query = new URLSearchParams()
  if (params.search) query.set('search', params.search)
  if (params.category) query.set('category', params.category)
  if (params.sort && params.sort !== 'newest') query.set('sort', params.sort)
  if (params.page && params.page > 1) query.set('page', String(params.page))
  if (params.pageSize) query.set('pageSize', String(params.pageSize))
  const text = query.toString()
  return text ? `?${text}` : ''
}

export function useProducts(params: ProductListParams) {
  return useQuery({
    queryKey: ['products', params],
    queryFn: () =>
      apiRequest<PagedProducts>(`/api/products${toQueryString(params)}`),
    placeholderData: keepPreviousData,
    staleTime: CATALOG_STALE_MS,
  })
}

export function useProduct(slug: string | undefined) {
  return useQuery({
    queryKey: ['product', slug],
    queryFn: () =>
      apiRequest<Product>(`/api/products/${encodeURIComponent(slug!)}`),
    enabled: !!slug,
    staleTime: CATALOG_STALE_MS,
  })
}

export function useCategories() {
  return useQuery({
    queryKey: ['categories'],
    queryFn: () => apiRequest<Category[]>('/api/categories'),
    staleTime: 5 * 60_000,
  })
}
