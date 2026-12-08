import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { AuthContext } from '@/features/auth/AuthContext'
import { RequireAdmin } from '@/features/auth/guards'
import { admin, customer } from '@/test/renderWithAuth'
import { AdminLayout } from './components/AdminLayout'
import AdminOrderDetailPage from './orders/AdminOrderDetailPage'
import AdminOrdersPage from './orders/AdminOrdersPage'
import AdminProductsPage from './products/AdminProductsPage'
import ProductFormPage from './products/ProductFormPage'
import { nextStatuses } from './types'
import { validateImage } from './products/schemas'

const CATEGORY = '22222222-2222-4222-8222-222222222222'
const ORDER_ID = 'abcdef12-0000-4000-8000-000000000000'

const category = { id: CATEGORY, name: 'Shirts', slug: 'shirts' }
const product = {
  id: '11111111-1111-4111-8111-111111111111',
  name: 'Linen Shirt',
  slug: 'linen-shirt',
  description: 'Soft',
  price: 25,
  stockQuantity: 4,
  imageUrl: null,
  isActive: true,
  categoryId: CATEGORY,
  categoryName: 'Shirts',
  categorySlug: 'shirts',
  createdAt: '2026-12-08T10:00:00Z',
}
const page = (items: unknown[]) => ({
  items,
  totalCount: items.length,
  page: 1,
  pageSize: 10,
})

function adminOrder(status: string) {
  return {
    id: ORDER_ID,
    status,
    subtotal: 20,
    total: 20,
    shippingAddress: {
      fullName: 'Casey',
      line1: '1 Main St',
      line2: null,
      city: 'Springfield',
      postalCode: '12345',
      country: 'US',
    },
    items: [
      {
        productId: product.id,
        productName: 'Linen Shirt',
        unitPrice: 10,
        quantity: 2,
        lineTotal: 20,
      },
    ],
    customer: { id: 'u1', email: 'casey@example.com', fullName: 'Casey' },
    createdAt: '2026-12-08T10:00:00Z',
    updatedAt: '2026-12-08T10:00:00Z',
  }
}

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}
type Handler = (url: string, init?: RequestInit) => Response | undefined
function mockFetch(handler: Handler) {
  const fn = vi.fn((input: RequestInfo | URL, init?: RequestInit) =>
    Promise.resolve(handler(String(input), init) ?? json({ title: 'x' }, 404)),
  )
  vi.stubGlobal('fetch', fn)
  return fn
}
const calls = (fn: ReturnType<typeof mockFetch>, method: string) =>
  fn.mock.calls.filter(([, init]) => init?.method === method)

function renderAdmin(path: string, auth = admin) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return render(
    <QueryClientProvider client={client}>
      <AuthContext.Provider value={auth}>
        <MemoryRouter initialEntries={[path]}>
          <Routes>
            <Route path="/" element={<p>Store home</p>} />
            <Route path="/login" element={<p>Login page</p>} />
            <Route path="/admin" element={<RequireAdmin />}>
              <Route element={<AdminLayout />}>
                <Route path="products" element={<AdminProductsPage />} />
                <Route path="products/new" element={<ProductFormPage />} />
                <Route path="products/:id/edit" element={<ProductFormPage />} />
                <Route path="orders" element={<AdminOrdersPage />} />
                <Route path="orders/:id" element={<AdminOrderDetailPage />} />
              </Route>
            </Route>
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('admin guard', () => {
  it('blocks a customer from the admin area and fetches nothing', () => {
    const fetchMock = mockFetch(() => undefined)
    renderAdmin('/admin/products', customer)
    expect(screen.getByRole('alert')).toHaveTextContent('Access denied')
    expect(screen.queryByText('FinnShop Admin')).not.toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the sidebar to an admin', async () => {
    mockFetch((url) =>
      url.startsWith('/api/admin/products') ? json(page([product])) : undefined,
    )
    renderAdmin('/admin/products')
    expect(await screen.findByText('Linen Shirt')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Orders' })).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: /Back to store/ }),
    ).toBeInTheDocument()
  })
})

describe('nextStatuses', () => {
  it('offers only valid next statuses', () => {
    expect(nextStatuses('Paid')).toEqual(['Shipped', 'Cancelled'])
    expect(nextStatuses('Shipped')).toEqual(['Delivered'])
    expect(nextStatuses('Pending')).toEqual(['Cancelled'])
    expect(nextStatuses('Delivered')).toEqual([])
    expect(nextStatuses('Cancelled')).toEqual([])
  })
})

describe('AdminOrderDetailPage status control', () => {
  function renderOrder(status: string, put?: Handler) {
    return mockFetch((url, init) => {
      if (url === `/api/admin/orders/${ORDER_ID}` && init?.method === 'GET')
        return json(adminOrder(status))
      if (init?.method === 'PUT') return put?.(url, init)
      return undefined
    })
  }

  it('shows only Ship and Cancel for a Paid order', async () => {
    renderOrder('Paid')
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    expect(
      await screen.findByRole('button', { name: 'Mark as shipped' }),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Cancel order' }),
    ).toBeInTheDocument()
    expect(
      screen.queryByRole('button', { name: 'Mark as delivered' }),
    ).not.toBeInTheDocument()
  })

  it('offers only Delivered for a Shipped order', async () => {
    renderOrder('Shipped')
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    expect(
      await screen.findByRole('button', { name: 'Mark as delivered' }),
    ).toBeInTheDocument()
    expect(
      screen.queryByRole('button', { name: 'Cancel order' }),
    ).not.toBeInTheDocument()
    expect(
      screen.queryByRole('button', { name: 'Mark as shipped' }),
    ).not.toBeInTheDocument()
  })

  it('offers nothing for a Delivered or Cancelled order', async () => {
    renderOrder('Cancelled')
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    expect(await screen.findByText(/no further changes/)).toBeInTheDocument()
    expect(
      screen.queryByRole('button', { name: /Mark|Cancel order/ }),
    ).not.toBeInTheDocument()
  })

  it('sends the status name and shows the new status', async () => {
    const fetchMock = renderOrder('Paid', () => json(adminOrder('Shipped')))
    const user = userEvent.setup()
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    await user.click(
      await screen.findByRole('button', { name: 'Mark as shipped' }),
    )
    expect(
      await screen.findByRole('button', { name: 'Mark as delivered' }),
    ).toBeInTheDocument()
    const [url, init] = calls(fetchMock, 'PUT')[0]
    expect(url).toBe(`/api/admin/orders/${ORDER_ID}/status`)
    expect(JSON.parse(String(init?.body))).toEqual({ status: 'Shipped' })
  })

  it('asks before cancelling', async () => {
    const fetchMock = renderOrder('Paid', () => json(adminOrder('Cancelled')))
    const user = userEvent.setup()
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    await user.click(
      await screen.findByRole('button', { name: 'Cancel order' }),
    )
    expect(calls(fetchMock, 'PUT')).toHaveLength(0)

    const dialog = await screen.findByRole('dialog')
    await user.click(
      within(dialog).getByRole('button', { name: 'Cancel order' }),
    )
    expect(await screen.findByText(/no further changes/)).toBeInTheDocument()
    expect(JSON.parse(String(calls(fetchMock, 'PUT')[0][1]?.body))).toEqual({
      status: 'Cancelled',
    })
  })

  it('moves focus into the cancel dialog and closes it with Escape', async () => {
    const fetchMock = renderOrder('Paid', () => json(adminOrder('Cancelled')))
    const user = userEvent.setup()
    renderAdmin(`/admin/orders/${ORDER_ID}`)
    await user.click(
      await screen.findByRole('button', { name: 'Cancel order' }),
    )

    const dialog = await screen.findByRole('dialog')
    expect(dialog).toContainElement(document.activeElement as HTMLElement)

    await user.keyboard('{Escape}')
    await waitFor(() =>
      expect(screen.queryByRole('dialog')).not.toBeInTheDocument(),
    )
    expect(calls(fetchMock, 'PUT')).toHaveLength(0)
  })
})

describe('AdminOrdersPage', () => {
  it('filters by status and shows the empty state', async () => {
    const fetchMock = mockFetch((url) =>
      url.startsWith('/api/admin/orders')
        ? json(page(url.includes('status=Shipped') ? [] : [adminOrder('Paid')]))
        : undefined,
    )
    const user = userEvent.setup()
    renderAdmin('/admin/orders')
    expect(await screen.findByText('casey@example.com')).toBeInTheDocument()
    await user.selectOptions(screen.getByLabelText('Status'), 'Shipped')
    expect(await screen.findByText('No shipped orders')).toBeInTheDocument()
    expect(
      fetchMock.mock.calls.some(([u]) => String(u).includes('status=Shipped')),
    ).toBe(true)
  })

  it('shows an error state with retry', async () => {
    mockFetch(() => json({ title: 'boom' }, 400))
    renderAdmin('/admin/orders')
    expect(await screen.findByRole('alert')).toHaveTextContent(/went wrong/)
    expect(
      screen.getByRole('button', { name: 'Try again' }),
    ).toBeInTheDocument()
  })
})

describe('AdminProductsPage', () => {
  it('deactivates a product only after confirming', async () => {
    const fetchMock = mockFetch((url, init) => {
      if (init?.method === 'DELETE') return new Response(null, { status: 204 })
      return url.startsWith('/api/admin/products')
        ? json(page([product]))
        : undefined
    })
    const user = userEvent.setup()
    renderAdmin('/admin/products')
    await user.click(
      await screen.findByRole('button', { name: 'Deactivate Linen Shirt' }),
    )
    expect(calls(fetchMock, 'DELETE')).toHaveLength(0)
    const dialog = await screen.findByRole('dialog')
    await user.click(within(dialog).getByRole('button', { name: 'Deactivate' }))
    await waitFor(() => expect(calls(fetchMock, 'DELETE')).toHaveLength(1))
    expect(calls(fetchMock, 'DELETE')[0][0]).toBe(
      `/api/admin/products/${product.id}`,
    )
  })

  it('shows the empty state', async () => {
    mockFetch(() => json(page([])))
    renderAdmin('/admin/products')
    expect(await screen.findByText('No products yet')).toBeInTheDocument()
  })
})

describe('ProductFormPage', () => {
  const categoriesHandler: Handler = (url) =>
    url === '/api/categories' ? json([category]) : undefined

  it('validates the fields without calling the API', async () => {
    const fetchMock = mockFetch(categoriesHandler)
    const user = userEvent.setup()
    renderAdmin('/admin/products/new')
    await user.type(screen.getByLabelText('Price'), '0')
    await user.clear(screen.getByLabelText('Stock'))
    await user.type(screen.getByLabelText('Stock'), '-1')
    await user.click(screen.getByRole('button', { name: 'Create product' }))

    expect(await screen.findByText('Name is required')).toBeInTheDocument()
    expect(screen.getAllByText('Choose a category')).toHaveLength(2)
    expect(screen.getByText('Price must be greater than 0')).toBeInTheDocument()
    expect(
      screen.getByText('Enter a whole number, 0 or more'),
    ).toBeInTheDocument()
    expect(calls(fetchMock, 'POST')).toHaveLength(0)
  })

  it('rejects a price with more than two decimals', async () => {
    mockFetch(categoriesHandler)
    const user = userEvent.setup()
    renderAdmin('/admin/products/new')
    await user.type(screen.getByLabelText('Price'), '1.999')
    await user.click(screen.getByRole('button', { name: 'Create product' }))
    expect(
      await screen.findByText('Enter a price such as 19.99'),
    ).toBeInTheDocument()
  })

  it('creates a product and returns to the list', async () => {
    const fetchMock = mockFetch((url, init) => {
      if (init?.method === 'POST' && url === '/api/admin/products')
        return json(product, 201)
      if (url.startsWith('/api/admin/products')) return json(page([product]))
      return categoriesHandler(url)
    })
    const user = userEvent.setup()
    renderAdmin('/admin/products/new')
    await screen.findByRole('option', { name: 'Shirts' })
    await user.type(screen.getByLabelText('Name'), 'Linen Shirt')
    await user.selectOptions(screen.getByLabelText('Category'), CATEGORY)
    await user.type(screen.getByLabelText('Price'), '25')
    await user.click(screen.getByRole('button', { name: 'Create product' }))

    expect(
      await screen.findByRole('heading', { name: 'Products' }),
    ).toBeInTheDocument()
    expect(JSON.parse(String(calls(fetchMock, 'POST')[0][1]?.body))).toEqual({
      name: 'Linen Shirt',
      description: '',
      price: 25,
      stockQuantity: 0,
      categoryId: CATEGORY,
    })
  })

  it('shows server validation errors next to the fields', async () => {
    mockFetch((url, init) => {
      if (init?.method === 'POST')
        return json(
          { title: 'Invalid', errors: { Name: ['Name already exists.'] } },
          400,
        )
      return categoriesHandler(url)
    })
    const user = userEvent.setup()
    renderAdmin('/admin/products/new')
    await screen.findByRole('option', { name: 'Shirts' })
    await user.type(screen.getByLabelText('Name'), 'Dup')
    await user.selectOptions(screen.getByLabelText('Category'), CATEGORY)
    await user.type(screen.getByLabelText('Price'), '5')
    await user.click(screen.getByRole('button', { name: 'Create product' }))
    expect(await screen.findByText('Name already exists.')).toBeInTheDocument()
  })

  it('rejects a bad image in the browser', async () => {
    mockFetch(categoriesHandler)
    const user = userEvent.setup({ applyAccept: false })
    renderAdmin('/admin/products/new')
    await user.upload(
      screen.getByLabelText('Image'),
      new File(['x'], 'notes.txt', { type: 'text/plain' }),
    )
    expect(
      await screen.findByText('Use a JPEG, PNG, or WebP image.'),
    ).toBeInTheDocument()
  })

  it('loads the product for editing and saves with PUT', async () => {
    const fetchMock = mockFetch((url, init) => {
      if (init?.method === 'PUT') return json({ ...product, price: 30 })
      if (url.startsWith('/api/admin/products')) return json(page([product]))
      return categoriesHandler(url)
    })
    const user = userEvent.setup()
    renderAdmin(`/admin/products/${product.id}/edit`)
    const price = await screen.findByLabelText('Price')
    expect(screen.getByLabelText('Name')).toHaveValue('Linen Shirt')
    await user.clear(price)
    await user.type(price, '30')
    await user.click(screen.getByRole('button', { name: 'Save changes' }))
    await waitFor(() => expect(calls(fetchMock, 'PUT')).toHaveLength(1))
    const [url, init] = calls(fetchMock, 'PUT')[0]
    expect(url).toBe(`/api/admin/products/${product.id}`)
    expect(JSON.parse(String(init?.body))).toMatchObject({
      price: 30,
      isActive: true,
    })
  })
})

describe('validateImage', () => {
  const file = (type: string, size = 10) => {
    const f = new File(['x'], 'a', { type })
    Object.defineProperty(f, 'size', { value: size })
    return f
  }
  it('accepts JPEG, PNG, and WebP up to 2 MB', () => {
    expect(validateImage(file('image/jpeg'))).toBeNull()
    expect(validateImage(file('image/png'))).toBeNull()
    expect(validateImage(file('image/webp', 2 * 1024 * 1024))).toBeNull()
  })
  it('rejects other types and large files', () => {
    expect(validateImage(file('image/gif'))).toMatch(/JPEG, PNG, or WebP/)
    expect(validateImage(file('image/png', 2 * 1024 * 1024 + 1))).toMatch(
      /2 MB/,
    )
  })
})
