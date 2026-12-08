import type { ComponentType } from 'react'
import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { StorefrontLayout } from '@/components/layout/StorefrontLayout'
import { RequireAdmin, RequireAuth } from '@/features/auth/guards'
import { Navigate } from 'react-router-dom'
import ErrorPage from '@/pages/ErrorPage'
import LoadingFallback from '@/pages/LoadingFallback'
import NotFoundPage from '@/pages/NotFoundPage'

/** Loads a route's default export on demand, so each page is its own chunk. */
function page(load: () => Promise<{ default: ComponentType }>) {
  return async () => ({ Component: (await load()).default })
}

export const routes: RouteObject[] = [
  {
    path: '/',
    element: <StorefrontLayout />,
    errorElement: <ErrorPage />,
    HydrateFallback: LoadingFallback,
    children: [
      { index: true, lazy: page(() => import('@/features/catalog/HomePage')) },
      {
        path: 'products',
        lazy: page(() => import('@/features/catalog/ProductsPage')),
      },
      {
        path: 'products/:slug',
        lazy: page(() => import('@/features/catalog/ProductDetailPage')),
      },
      { path: 'cart', lazy: page(() => import('@/features/cart/CartPage')) },
      { path: 'login', lazy: page(() => import('@/features/auth/LoginPage')) },
      {
        path: 'register',
        lazy: page(() => import('@/features/auth/RegisterPage')),
      },
      {
        element: <RequireAuth />,
        children: [
          {
            path: 'checkout',
            lazy: page(() => import('@/features/checkout/CheckoutPage')),
          },
          {
            path: 'orders',
            lazy: page(() => import('@/features/orders/OrdersPage')),
          },
          {
            path: 'orders/:id',
            lazy: page(() => import('@/features/orders/OrderDetailPage')),
          },
          {
            path: 'orders/:id/confirmation',
            lazy: page(() => import('@/features/orders/OrderConfirmationPage')),
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
  {
    // The admin area has its own layout, outside the storefront one.
    path: '/admin',
    element: <RequireAdmin />,
    errorElement: <ErrorPage />,
    HydrateFallback: LoadingFallback,
    children: [
      {
        lazy: async () => ({
          Component: (await import('@/features/admin/components/AdminLayout'))
            .AdminLayout,
        }),
        children: [
          { index: true, element: <Navigate to="products" replace /> },
          {
            path: 'products',
            lazy: page(
              () => import('@/features/admin/products/AdminProductsPage'),
            ),
          },
          {
            path: 'products/new',
            lazy: page(
              () => import('@/features/admin/products/ProductFormPage'),
            ),
          },
          {
            path: 'products/:id/edit',
            lazy: page(
              () => import('@/features/admin/products/ProductFormPage'),
            ),
          },
          {
            path: 'orders',
            lazy: page(() => import('@/features/admin/orders/AdminOrdersPage')),
          },
          {
            path: 'orders/:id',
            lazy: page(
              () => import('@/features/admin/orders/AdminOrderDetailPage'),
            ),
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]

export const router = createBrowserRouter(routes)
