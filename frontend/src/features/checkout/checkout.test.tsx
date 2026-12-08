import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { AuthContext } from '@/features/auth/AuthContext'
import OrderConfirmationPage from '@/features/orders/OrderConfirmationPage'
import OrderDetailPage from '@/features/orders/OrderDetailPage'
import OrdersPage from '@/features/orders/OrdersPage'
import { customer } from '@/test/renderWithAuth'
import CheckoutPage from './CheckoutPage'

const A = '11111111-1111-4111-8111-111111111111'
const ORDER_ID = 'abcdef12-0000-4000-8000-000000000000'

const cartItem = {
  productId: A,
  slug: 'linen-shirt',
  name: 'Linen Shirt',
  imagePath: null,
  unitPrice: 10,
  quantity: 2,
  lineTotal: 20,
  availableStock: 5,
  isAvailable: true,
}
const cart = { items: [cartItem], subtotal: 20, itemCount: 2 }
const emptyCart = { items: [], subtotal: 0, itemCount: 0 }

const order = {
  id: ORDER_ID,
  status: 'Paid',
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
      productId: A,
      productName: 'Linen Shirt',
      unitPrice: 10,
      quantity: 2,
      lineTotal: 20,
    },
  ],
  createdAt: '2026-12-08T10:00:00Z',
  updatedAt: '2026-12-08T10:00:00Z',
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

function renderApp(path: string) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  return render(
    <QueryClientProvider client={client}>
      <AuthContext.Provider value={customer}>
        <MemoryRouter initialEntries={[path]}>
          <Routes>
            <Route path="/cart" element={<p>Cart page</p>} />
            <Route path="/checkout" element={<CheckoutPage />} />
            <Route path="/orders" element={<OrdersPage />} />
            <Route path="/orders/:id" element={<OrderDetailPage />} />
            <Route
              path="/orders/:id/confirmation"
              element={<OrderConfirmationPage />}
            />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>,
  )
}

async function fillAddress(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText('Address line 1'), '1 Main St')
  await user.type(screen.getByLabelText('City'), 'Springfield')
  await user.type(screen.getByLabelText('Postal code'), '12345')
  await user.type(screen.getByLabelText(/Country/), 'us')
}

const placeOrder = () =>
  screen.getByRole('button', { name: /Place order|Placing/ })
const orderCalls = (fn: ReturnType<typeof mockFetch>) =>
  fn.mock.calls.filter(
    ([u, i]) => String(u) === '/api/orders' && i?.method === 'POST',
  )

afterEach(() => vi.unstubAllGlobals())

describe('CheckoutPage', () => {
  it('redirects an empty cart to the cart page', async () => {
    mockFetch((url) => (url === '/api/cart' ? json(emptyCart) : undefined))
    renderApp('/checkout')
    expect(await screen.findByText('Cart page')).toBeInTheDocument()
  })

  it('shows the server totals and prefills the name', async () => {
    mockFetch((url) => (url === '/api/cart' ? json(cart) : undefined))
    renderApp('/checkout')
    expect(await screen.findByText('Subtotal (2 items)')).toBeInTheDocument()
    expect(screen.getAllByText('$20.00')).toHaveLength(2)
    expect(screen.getByLabelText('Full name')).toHaveValue('Casey')
  })

  it('validates the address without calling the API', async () => {
    const fetchMock = mockFetch((url) =>
      url === '/api/cart' ? json(cart) : undefined,
    )
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await user.type(screen.getByLabelText(/Country/), 'U')
    await user.click(placeOrder())

    expect(await screen.findByText('Address is required')).toBeInTheDocument()
    expect(screen.getByText('City is required')).toBeInTheDocument()
    expect(screen.getByText('Postal code is required')).toBeInTheDocument()
    expect(
      screen.getByText('Use a 2-letter country code, for example US'),
    ).toBeInTheDocument()
    expect(orderCalls(fetchMock)).toHaveLength(0)
  })

  it('places an order once, even on a double click, and shows the confirmation', async () => {
    let release!: () => void
    const gate = new Promise<void>((r) => (release = r))
    const fetchMock = vi.fn(
      async (input: RequestInfo | URL, init?: RequestInit) => {
        const url = String(input)
        if (url === '/api/cart') return json(cart)
        if (url === '/api/orders' && init?.method === 'POST') {
          await gate
          return json(order, 201)
        }
        if (url === `/api/orders/${ORDER_ID}`) return json(order)
        return json({ title: 'x' }, 404)
      },
    )
    vi.stubGlobal('fetch', fetchMock)
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await fillAddress(user)

    await user.dblClick(placeOrder())
    expect(placeOrder()).toBeDisabled()
    release()

    expect(
      await screen.findByText('Thank you, your order is placed'),
    ).toBeInTheDocument()
    const calls = orderCalls(fetchMock as ReturnType<typeof mockFetch>)
    expect(calls).toHaveLength(1)
    const headers = new Headers(calls[0][1]?.headers)
    expect(headers.get('Idempotency-Key')).toMatch(/^[0-9a-f-]{36}$/)
    expect(JSON.parse(String(calls[0][1]?.body))).toEqual({
      shippingAddress: {
        fullName: 'Casey',
        line1: '1 Main St',
        line2: null,
        city: 'Springfield',
        postalCode: '12345',
        country: 'US',
      },
      paymentToken: 'tok_success',
    })
  })

  it('keeps the form values and the same idempotency key after a payment failure', async () => {
    let attempt = 0
    const fetchMock = mockFetch((url, init) => {
      if (url === '/api/cart') return json(cart)
      if (url === '/api/orders' && init?.method === 'POST')
        return ++attempt === 1
          ? json(
              { title: 'Your payment was declined.', code: 'payment_failed' },
              402,
            )
          : json(order, 201)
      if (url === `/api/orders/${ORDER_ID}`) return json(order)
      return undefined
    })
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await fillAddress(user)
    await user.click(screen.getByLabelText('Simulate failed payment'))
    await user.click(placeOrder())

    expect(
      await screen.findByText('Your payment was declined.'),
    ).toBeInTheDocument()
    expect(
      JSON.parse(String(orderCalls(fetchMock)[0][1]?.body)).paymentToken,
    ).toBe('tok_fail')
    expect(screen.getByLabelText('Address line 1')).toHaveValue('1 Main St')
    expect(screen.getByLabelText('City')).toHaveValue('Springfield')
    expect(placeOrder()).toBeEnabled()

    await user.click(screen.getByLabelText('Pay now (test)'))
    await user.click(placeOrder())
    await screen.findByText('Thank you, your order is placed')
    const [first, second] = orderCalls(fetchMock).map(([, i]) =>
      new Headers(i?.headers).get('Idempotency-Key'),
    )
    expect(second).toBe(first)
  })

  it('lists the short products and links to the cart on a stock conflict', async () => {
    mockFetch((url, init) => {
      if (url === '/api/cart') return json(cart)
      if (url === '/api/orders' && init?.method === 'POST')
        return json(
          {
            title:
              'Some items are no longer available in the quantity requested.',
            code: 'insufficient_stock',
            products: [
              {
                productId: A,
                productName: 'Linen Shirt',
                requested: 2,
                available: 1,
              },
            ],
          },
          409,
        )
      return undefined
    })
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await fillAddress(user)
    await user.click(placeOrder())

    expect(
      await screen.findByText(/Linen Shirt: you asked for 2, only 1 available/),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Review your cart' }),
    ).toHaveAttribute('href', '/cart')
  })

  it('links to the cart when items are unavailable', async () => {
    mockFetch((url, init) => {
      if (url === '/api/cart') return json(cart)
      if (url === '/api/orders' && init?.method === 'POST')
        return json(
          {
            title: 'Some items are no longer for sale.',
            code: 'items_unavailable',
          },
          400,
        )
      return undefined
    })
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await fillAddress(user)
    await user.click(placeOrder())
    expect(
      await screen.findByText('Some items are no longer for sale.'),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Review your cart' }),
    ).toBeInTheDocument()
  })

  it('shows server field errors under the address fields', async () => {
    mockFetch((url, init) => {
      if (url === '/api/cart') return json(cart)
      if (url === '/api/orders' && init?.method === 'POST')
        return json(
          {
            title: 'One or more validation errors occurred.',
            errors: {
              'ShippingAddress.PostalCode': ['Postal code is not valid.'],
            },
          },
          400,
        )
      return undefined
    })
    const user = userEvent.setup()
    renderApp('/checkout')
    await screen.findByText('Subtotal (2 items)')
    await fillAddress(user)
    await user.click(placeOrder())
    expect(
      await screen.findByText('Postal code is not valid.'),
    ).toBeInTheDocument()
  })
})

describe('Order history', () => {
  it('lists orders with status and total', async () => {
    mockFetch((url) =>
      url === '/api/orders'
        ? json({ items: [order], page: 1, pageSize: 10, totalCount: 1 })
        : undefined,
    )
    renderApp('/orders')
    expect(await screen.findByText('Order ABCDEF12')).toBeInTheDocument()
    expect(screen.getByText('Paid')).toBeInTheDocument()
    expect(screen.getByText('$20.00')).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: /Order ABCDEF12/ }),
    ).toHaveAttribute('href', `/orders/${ORDER_ID}`)
  })

  it('shows an empty state', async () => {
    mockFetch((url) =>
      url === '/api/orders'
        ? json({ items: [], page: 1, pageSize: 10, totalCount: 0 })
        : undefined,
    )
    renderApp('/orders')
    expect(
      await screen.findByText('You have no orders yet'),
    ).toBeInTheDocument()
  })

  it('pages the list', async () => {
    const fetchMock = mockFetch((url) =>
      url.startsWith('/api/orders')
        ? json({ items: [order], page: 1, pageSize: 10, totalCount: 25 })
        : undefined,
    )
    const user = userEvent.setup()
    renderApp('/orders')
    expect(await screen.findByText('Page 1 of 3')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: /Next/ }))
    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(([u]) => String(u) === '/api/orders?page=2'),
      ).toBe(true),
    )
  })

  it('shows the order detail with prices at purchase and the address', async () => {
    mockFetch((url) =>
      url === `/api/orders/${ORDER_ID}` ? json(order) : undefined,
    )
    renderApp(`/orders/${ORDER_ID}`)
    expect(await screen.findByText('Order ABCDEF12')).toBeInTheDocument()
    expect(screen.getByText('Linen Shirt')).toBeInTheDocument()
    expect(screen.getByText('1 Main St')).toBeInTheDocument()
    expect(screen.queryByText('Thank you, your order is placed')).toBeNull()
  })

  it('shows not found for an order that is not the user’s', async () => {
    mockFetch(() =>
      json({ title: 'Order not found', code: 'order_not_found' }, 404),
    )
    renderApp(`/orders/${ORDER_ID}`)
    expect(await screen.findByText('Order not found')).toBeInTheDocument()
  })
})
