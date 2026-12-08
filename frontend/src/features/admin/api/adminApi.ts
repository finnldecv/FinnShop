import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query'
import { apiRequest } from '@/lib/api'
import type {
  AdminOrder,
  AdminProduct,
  OrderStatusName,
  PagedAdminOrders,
  PagedAdminProducts,
} from '../types'

export const ADMIN_PAGE_SIZE = 10

const PRODUCTS_KEY = ['admin', 'products'] as const
const ORDERS_KEY = ['admin', 'orders'] as const

function queryString(params: Record<string, string | number | undefined>) {
  const query = new URLSearchParams()
  for (const [key, value] of Object.entries(params))
    if (value !== undefined && value !== '') query.set(key, String(value))
  const text = query.toString()
  return text ? `?${text}` : ''
}

// --- Products ---------------------------------------------------------------

export function useAdminProducts(params: { search: string; page: number }) {
  return useQuery({
    queryKey: [...PRODUCTS_KEY, 'list', params],
    queryFn: () =>
      apiRequest<PagedAdminProducts>(
        `/api/admin/products${queryString({
          search: params.search,
          page: params.page > 1 ? params.page : undefined,
          pageSize: ADMIN_PAGE_SIZE,
        })}`,
      ),
    placeholderData: keepPreviousData,
  })
}

/** The admin list has no get-by-id endpoint, so the edit form finds the product by id. */
export function useAdminProduct(id: string | undefined) {
  return useQuery({
    queryKey: [...PRODUCTS_KEY, 'detail', id],
    queryFn: async () => {
      const first = await apiRequest<PagedAdminProducts>(
        `/api/admin/products?pageSize=50`,
      )
      const pages = Math.ceil(Number(first.totalCount) / Number(first.pageSize))
      for (let page = 1; page <= pages; page++) {
        const result =
          page === 1
            ? first
            : await apiRequest<PagedAdminProducts>(
                `/api/admin/products?pageSize=50&page=${page}`,
              )
        const found = result.items.find((p) => p.id === id)
        if (found) return found
      }
      return null
    },
    enabled: !!id,
  })
}

export interface ProductPayload {
  name: string
  description: string
  price: number
  stockQuantity: number
  categoryId: string
}

/** Everything the storefront shows about products is stale after a change. */
function useRefreshCatalog() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: PRODUCTS_KEY })
    void queryClient.invalidateQueries({ queryKey: ['products'] })
    void queryClient.invalidateQueries({ queryKey: ['product'] })
  }
}

export function useSaveProduct() {
  const refresh = useRefreshCatalog()
  return useMutation({
    mutationFn: async ({
      id,
      payload,
      isActive,
      image,
    }: {
      id?: string
      payload: ProductPayload
      isActive: boolean
      image: File | null
    }) => {
      let product = id
        ? await apiRequest<AdminProduct>(`/api/admin/products/${id}`, {
            method: 'PUT',
            body: { ...payload, isActive },
          })
        : await apiRequest<AdminProduct>('/api/admin/products', {
            method: 'POST',
            body: payload,
          })
      if (image) {
        const form = new FormData()
        form.append('file', image)
        try {
          product = await apiRequest<AdminProduct>(
            `/api/admin/products/${product.id}/image`,
            { method: 'POST', body: form },
          )
        } catch (error) {
          // The product exists now; tell the caller so it can go on to edit it.
          throw new ImageUploadError(product, error)
        }
      }
      // A new product starts active; honour an inactive choice made on create.
      if (!id && !isActive)
        product = await apiRequest<AdminProduct>(
          `/api/admin/products/${product.id}`,
          { method: 'PUT', body: { ...payload, isActive: false } },
        )
      return product
    },
    onSettled: refresh,
  })
}

export class ImageUploadError extends Error {
  readonly product: AdminProduct
  readonly cause: unknown
  constructor(product: AdminProduct, cause: unknown) {
    super('The product was saved, but the image upload failed.')
    this.name = 'ImageUploadError'
    this.product = product
    this.cause = cause
  }
}

export function useDeactivateProduct() {
  const refresh = useRefreshCatalog()
  return useMutation({
    mutationFn: (id: string) =>
      apiRequest(`/api/admin/products/${id}`, { method: 'DELETE' }),
    onSuccess: refresh,
  })
}

// --- Orders -----------------------------------------------------------------

export function useAdminOrders(params: {
  status: OrderStatusName | undefined
  page: number
}) {
  return useQuery({
    queryKey: [...ORDERS_KEY, 'list', params],
    queryFn: () =>
      apiRequest<PagedAdminOrders>(
        `/api/admin/orders${queryString({
          status: params.status,
          page: params.page > 1 ? params.page : undefined,
          pageSize: ADMIN_PAGE_SIZE,
        })}`,
      ),
    placeholderData: keepPreviousData,
  })
}

export function useAdminOrder(id: string | undefined) {
  return useQuery({
    queryKey: [...ORDERS_KEY, 'detail', id],
    queryFn: () =>
      apiRequest<AdminOrder>(`/api/admin/orders/${encodeURIComponent(id!)}`),
    enabled: !!id,
  })
}

export function useUpdateOrderStatus(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (status: OrderStatusName) =>
      apiRequest<AdminOrder>(`/api/admin/orders/${id}/status`, {
        method: 'PUT',
        body: { status },
      }),
    onSuccess: (order) => {
      queryClient.setQueryData([...ORDERS_KEY, 'detail', id], order)
      void queryClient.invalidateQueries({ queryKey: [...ORDERS_KEY, 'list'] })
      // Cancelling restores stock and the customer sees the new status.
      void queryClient.invalidateQueries({ queryKey: PRODUCTS_KEY })
      void queryClient.invalidateQueries({ queryKey: ['orders'] })
    },
  })
}
