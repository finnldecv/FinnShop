import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { AuthContext } from '@/features/auth/AuthContext'
import { anonymous } from '@/test/renderWithAuth'
import ProductsPage from './ProductsPage'
import ProductDetailPage from './ProductDetailPage'
import { ProductCard } from './components/ProductCard'
import type { Product } from './types'

const product: Product = {
  id: '1',
  name: 'Linen Shirt',
  slug: 'linen-shirt',
  description: 'Soft.',
  price: 29.5,
  stockQuantity: 10,
  imageUrl: null,
  isActive: true,
  categoryId: 'c1',
  categoryName: 'Tops',
  categorySlug: 'tops',
  createdAt: '2026-01-01T00:00:00Z',
}

const categories = [
  { id: 'c1', name: 'Tops', slug: 'tops' },
  { id: 'c2', name: 'Shoes', slug: 'shoes' },
]

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function mockApi(items: Product[]) {
  const fetchMock = vi.fn((input: RequestInfo | URL) => {
    const url = String(input)
    if (url.startsWith('/api/categories'))
      return Promise.resolve(json(categories))
    if (url.startsWith('/api/products/missing'))
      return Promise.resolve(json({ title: 'Not found' }, 404))
    return Promise.resolve(
      json({ items, page: 1, pageSize: 12, totalCount: items.length }),
    )
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function LocationProbe() {
  const location = useLocation()
  return <p data-testid="location">{location.pathname + location.search}</p>
}

function renderAt(path: string) {
  return render(
    <QueryClientProvider
      client={
        new QueryClient({ defaultOptions: { queries: { retry: false } } })
      }
    >
      <AuthContext.Provider value={anonymous}>
        <MemoryRouter initialEntries={[path]}>
          <LocationProbe />
          <Routes>
            <Route path="/products" element={<ProductsPage />} />
            <Route path="/products/:slug" element={<ProductDetailPage />} />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

afterEach(() => {
  vi.unstubAllGlobals()
  vi.useRealTimers()
})

describe('ProductCard', () => {
  function renderCard(p: Product) {
    return render(
      <QueryClientProvider client={new QueryClient()}>
        <AuthContext.Provider value={anonymous}>
          <MemoryRouter>
            <ProductCard product={p} />
          </MemoryRouter>
        </AuthContext.Provider>
      </QueryClientProvider>,
    )
  }

  it('links to the product page and shows name and price', () => {
    renderCard(product)
    expect(screen.getByRole('link')).toHaveAttribute(
      'href',
      '/products/linen-shirt',
    )
    expect(screen.getByText('Linen Shirt')).toBeInTheDocument()
    expect(screen.getByText('$29.50')).toBeInTheDocument()
    expect(screen.queryByText('Out of stock')).not.toBeInTheDocument()
  })

  it('shows Out of stock when stock is zero', () => {
    renderCard({ ...product, stockQuantity: 0 })
    expect(screen.getAllByText('Out of stock')).toHaveLength(2) // badge and button
    expect(screen.getByRole('button', { name: 'Out of stock' })).toBeDisabled()
  })
})

describe('ProductsPage', () => {
  it('shows the empty state and clears filters', async () => {
    mockApi([])
    const user = userEvent.setup()
    renderAt('/products?search=zzz&category=tops')

    expect(await screen.findByText('No products found')).toBeInTheDocument()
    await user.click(
      screen.getAllByRole('button', { name: 'Clear filters' })[0],
    )

    expect(screen.getByTestId('location')).toHaveTextContent(/^\/products$/)
  })

  it('shows an error state with retry', async () => {
    const fetchMock = vi.fn().mockResolvedValue(json({ title: 'boom' }, 400))
    vi.stubGlobal('fetch', fetchMock)
    renderAt('/products')

    // One alert for the product list and one for the category filter.
    expect(await screen.findAllByRole('alert')).toHaveLength(2)
    expect(screen.getAllByRole('button', { name: 'Try again' })).toHaveLength(2)
  })

  it('offers a retry when only the categories fail', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn((input: RequestInfo | URL) =>
        Promise.resolve(
          String(input).startsWith('/api/categories')
            ? json({ title: 'boom' }, 400)
            : json({ items: [product], page: 1, pageSize: 12, totalCount: 1 }),
        ),
      ),
    )
    renderAt('/products')

    expect(
      await screen.findByText(/Categories could not be loaded/),
    ).toBeInTheDocument()
    expect(await screen.findByText('Linen Shirt')).toBeInTheDocument()
  })

  it('writes category and sort to the URL and resets the page', async () => {
    mockApi([product])
    const user = userEvent.setup()
    renderAt('/products?page=2')
    await screen.findByText('Linen Shirt')
    await screen.findByRole('option', { name: 'Shoes' })

    await user.selectOptions(screen.getByLabelText('Category'), 'shoes')
    expect(screen.getByTestId('location')).toHaveTextContent(
      '/products?category=shoes',
    )

    await user.selectOptions(screen.getByLabelText('Sort by'), 'priceAsc')
    expect(screen.getByTestId('location')).toHaveTextContent(
      '/products?category=shoes&sort=priceAsc',
    )
  })

  it('debounces the search box before updating the URL', async () => {
    mockApi([product])
    renderAt('/products')
    await screen.findByText('Linen Shirt')

    vi.useFakeTimers()
    const input = screen.getByLabelText('Search')
    await act(async () => {
      const { fireEvent } = await import('@testing-library/react')
      fireEvent.change(input, { target: { value: 'shirt' } })
      await vi.advanceTimersByTimeAsync(200)
    })
    expect(screen.getByTestId('location')).toHaveTextContent(/^\/products$/)

    await act(async () => {
      await vi.advanceTimersByTimeAsync(150)
    })
    expect(screen.getByTestId('location')).toHaveTextContent(
      '/products?search=shirt',
    )
  })
})

describe('ProductDetailPage', () => {
  it('shows a not-found state for an unknown slug', async () => {
    mockApi([])
    renderAt('/products/missing')
    expect(await screen.findByText('Product not found')).toBeInTheDocument()
  })
})
