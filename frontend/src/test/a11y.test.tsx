import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { axe } from 'jest-axe'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { StorefrontLayout } from '@/components/layout/StorefrontLayout'
import { AuthContext, type AuthState } from '@/features/auth/AuthContext'
import LoginPage from '@/features/auth/LoginPage'
import CartPage from '@/features/cart/CartPage'
import ProductDetailPage from '@/features/catalog/ProductDetailPage'
import ProductsPage from '@/features/catalog/ProductsPage'
import CheckoutPage from '@/features/checkout/CheckoutPage'
import { anonymous, customer } from '@/test/renderWithAuth'

const A = '11111111-1111-4111-8111-111111111111'

const product = {
  id: A,
  name: 'Linen Shirt',
  slug: 'linen-shirt',
  description: 'Soft and light.',
  price: 29.5,
  stockQuantity: 10,
  imageUrl: null,
  isActive: true,
  categoryId: 'c1',
  categoryName: 'Tops',
  categorySlug: 'tops',
  createdAt: '2026-01-01T00:00:00Z',
}
const cart = {
  items: [
    {
      productId: A,
      slug: 'linen-shirt',
      name: 'Linen Shirt',
      imagePath: null,
      unitPrice: 10,
      quantity: 2,
      lineTotal: 20,
      availableStock: 5,
      isAvailable: true,
    },
    {
      productId: 'gone',
      slug: 'old-hat',
      name: 'Old Hat',
      imagePath: null,
      unitPrice: 5,
      quantity: 1,
      lineTotal: 5,
      availableStock: 0,
      isAvailable: false,
    },
  ],
  subtotal: 20,
  itemCount: 2,
}

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function mockApi() {
  vi.stubGlobal(
    'fetch',
    vi.fn((input: RequestInfo | URL) => {
      const url = String(input)
      if (url.startsWith('/api/categories'))
        return Promise.resolve(json([{ id: 'c1', name: 'Tops', slug: 'tops' }]))
      if (url.startsWith('/api/products/linen-shirt'))
        return Promise.resolve(json(product))
      if (url.startsWith('/api/products'))
        return Promise.resolve(
          json({ items: [product], page: 1, pageSize: 12, totalCount: 1 }),
        )
      if (url.startsWith('/api/cart')) return Promise.resolve(json(cart))
      return Promise.resolve(json({ title: 'Not found' }, 404))
    }),
  )
}

/** Renders a page inside the real storefront layout so landmarks are checked too. */
function renderPage(path: string, auth: AuthState = anonymous) {
  return render(
    <QueryClientProvider
      client={
        new QueryClient({ defaultOptions: { queries: { retry: false } } })
      }
    >
      <AuthContext.Provider value={auth}>
        <MemoryRouter initialEntries={[path]}>
          <Routes>
            <Route element={<StorefrontLayout />}>
              <Route path="/products" element={<ProductsPage />} />
              <Route path="/products/:slug" element={<ProductDetailPage />} />
              <Route path="/cart" element={<CartPage />} />
              <Route path="/checkout" element={<CheckoutPage />} />
              <Route path="/login" element={<LoginPage />} />
            </Route>
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

async function expectNoViolations(container: HTMLElement) {
  const results = await axe(container)
  // Listing the violations makes a failure readable.
  expect(results.violations.map((v) => `${v.id}: ${v.nodes[0]?.html}`)).toEqual(
    [],
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('accessibility (axe)', () => {
  it('reports a violation, so the checks above can fail', async () => {
    const { container } = render(<input type="text" />)
    const results = await axe(container)
    expect(results.violations.map((v) => v.id)).toContain('label')
  })

  it('catalog list has no violations', async () => {
    mockApi()
    const { container } = renderPage('/products')
    await screen.findByRole('heading', { name: 'Linen Shirt' })
    await expectNoViolations(container)
  })

  it('product detail has no violations', async () => {
    mockApi()
    const { container } = renderPage('/products/linen-shirt')
    await screen.findByRole('heading', { name: 'Linen Shirt', level: 1 })
    await expectNoViolations(container)
  })

  it('cart has no violations', async () => {
    mockApi()
    const { container } = renderPage('/cart', customer)
    await screen.findByText('Order summary')
    await expectNoViolations(container)
  })

  it('checkout has no violations', async () => {
    mockApi()
    const { container } = renderPage('/checkout', customer)
    await screen.findByLabelText('Address line 1')
    await expectNoViolations(container)
  })

  it('login has no violations', async () => {
    mockApi()
    const { container } = renderPage('/login')
    await screen.findByRole('button', { name: 'Sign in', hidden: false })
    await expectNoViolations(container)
  })
})
