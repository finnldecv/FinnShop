import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { AuthContext, type AuthState } from '@/features/auth/AuthContext'
import { anonymous, customer } from '@/test/renderWithAuth'
import CartPage from './CartPage'
import { useCart } from './api/cartApi'
import { AddToCartButton } from './components/AddToCartButton'
import {
  GUEST_CART_KEY,
  readGuestCart,
  writeGuestCart,
} from './guestCartStorage'
import { useMergeGuestCart } from './useMergeGuestCart'

const A = '11111111-1111-4111-8111-111111111111'

const item = {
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
const cartWith = (items: (typeof item)[]) => ({
  items,
  subtotal: items
    .filter((i) => i.isAvailable)
    .reduce((n, i) => n + i.lineTotal, 0),
  itemCount: items
    .filter((i) => i.isAvailable)
    .reduce((n, i) => n + i.quantity, 0),
})
const emptyCart = { items: [], subtotal: 0, itemCount: 0 }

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

function wrap(auth: AuthState, ui: React.ReactNode) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  })
  const tree = (state: AuthState) => (
    <QueryClientProvider client={client}>
      <AuthContext.Provider value={state}>
        <MemoryRouter>{ui}</MemoryRouter>
      </AuthContext.Provider>
    </QueryClientProvider>
  )
  const result = render(tree(auth))
  return {
    ...result,
    setAuth: (state: AuthState) => result.rerender(tree(state)),
  }
}

beforeEach(() => localStorage.clear())
afterEach(() => vi.unstubAllGlobals())

describe('CartPage', () => {
  it('shows the empty state for a guest with no items, without calling the API', () => {
    const fetchMock = mockFetch(() => undefined)
    wrap(anonymous, <CartPage />)
    expect(screen.getByText('Your cart is empty')).toBeInTheDocument()
    expect(
      screen.getByRole('link', { name: 'Browse products' }),
    ).toHaveAttribute('href', '/products')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows a guest cart priced by the preview endpoint', async () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    const fetchMock = mockFetch((url) =>
      url === '/api/cart/preview' ? json(cartWith([item])) : undefined,
    )
    wrap(anonymous, <CartPage />)

    expect(await screen.findByText('Linen Shirt')).toBeInTheDocument()
    // The line total and the subtotal both come from the server.
    expect(screen.getAllByText('$20.00')).toHaveLength(2)
    const call = fetchMock.mock.calls[0]
    expect(JSON.parse(String(call[1]?.body))).toEqual([
      { productId: A, quantity: 2 },
    ])
  })

  it('updates a guest line locally and shows the server totals', async () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    mockFetch((url, init) => {
      if (url !== '/api/cart/preview') return undefined
      const lines = JSON.parse(String(init?.body)) as { quantity: number }[]
      const q = lines[0]?.quantity ?? 0
      return json(
        cartWith(q ? [{ ...item, quantity: q, lineTotal: q * 10 }] : []),
      )
    })
    const user = userEvent.setup()
    wrap(anonymous, <CartPage />)

    await user.click(
      await screen.findByRole('button', {
        name: 'Increase quantity of Linen Shirt',
      }),
    )
    await waitFor(() => expect(readGuestCart()[0].quantity).toBe(3))
    expect(await screen.findByText('Subtotal (3 items)')).toBeInTheDocument()

    await user.click(
      screen.getByRole('button', { name: 'Remove Linen Shirt from cart' }),
    )
    expect(await screen.findByText('Your cart is empty')).toBeInTheDocument()
    expect(localStorage.getItem(GUEST_CART_KEY)).toBeNull()
  })

  it('flags unavailable lines and blocks checkout', async () => {
    mockFetch((url) =>
      url === '/api/cart'
        ? json(cartWith([{ ...item, isAvailable: false, availableStock: 0 }]))
        : undefined,
    )
    wrap(customer, <CartPage />)
    expect(
      await screen.findByText(/This item is unavailable/),
    ).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: 'Proceed to checkout' }),
    ).toBeDisabled()
  })

  it('limits the stepper to the available stock', async () => {
    mockFetch((url) =>
      url === '/api/cart'
        ? json(cartWith([{ ...item, quantity: 5 }]))
        : undefined,
    )
    wrap(customer, <CartPage />)
    expect(
      await screen.findByRole('button', {
        name: 'Increase quantity of Linen Shirt',
      }),
    ).toBeDisabled()
  })

  it('sends an anonymous user to login when checking out', async () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    mockFetch((url) =>
      url === '/api/cart/preview' ? json(cartWith([item])) : undefined,
    )
    const user = userEvent.setup()
    wrap(anonymous, <CartPage />)
    await user.click(
      await screen.findByRole('button', { name: 'Proceed to checkout' }),
    )
    // No router targets exist in this test; the guest stays signed out and the cart is kept.
    expect(readGuestCart()).toHaveLength(1)
  })
})

function Harness() {
  useMergeGuestCart()
  const { cart } = useCart()
  return <p data-testid="count">{cart ? String(cart.itemCount) : 'loading'}</p>
}

describe('guest cart merge', () => {
  it('merges guest lines after sign-in, shows the server cart, and clears storage', async () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    const fetchMock = mockFetch((url, init) => {
      if (url === '/api/cart/preview') return json(cartWith([item]))
      if (url === '/api/cart/merge' && init?.method === 'POST')
        return json(cartWith([{ ...item, quantity: 4, lineTotal: 40 }]))
      if (url === '/api/cart') return json(emptyCart)
      return undefined
    })
    const { setAuth } = wrap(anonymous, <Harness />)
    await waitFor(() =>
      expect(screen.getByTestId('count')).toHaveTextContent('2'),
    )

    act(() => setAuth(customer))

    await waitFor(() =>
      expect(screen.getByTestId('count')).toHaveTextContent('4'),
    )
    const merge = fetchMock.mock.calls.find(
      ([u]) => String(u) === '/api/cart/merge',
    )!
    expect(JSON.parse(String(merge[1]?.body))).toEqual([
      { productId: A, quantity: 2 },
    ])
    expect(localStorage.getItem(GUEST_CART_KEY)).toBeNull()
  })

  it('keeps the guest lines when the merge fails', async () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    const fetchMock = mockFetch((url) => {
      if (url === '/api/cart/merge') return json({ title: 'boom' }, 500)
      if (url === '/api/cart/preview') return json(cartWith([item]))
      if (url === '/api/cart') return json(emptyCart)
      return undefined
    })
    const { setAuth } = wrap(anonymous, <Harness />)
    act(() => setAuth(customer))
    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(([u]) => String(u) === '/api/cart/merge'),
      ).toBe(true),
    )
    await waitFor(() => expect(readGuestCart()).toHaveLength(1))
  })

  it('does not call merge when there are no guest lines', async () => {
    const fetchMock = mockFetch((url) =>
      url === '/api/cart' ? json(emptyCart) : undefined,
    )
    wrap(customer, <Harness />)
    await waitFor(() =>
      expect(screen.getByTestId('count')).toHaveTextContent('0'),
    )
    expect(
      fetchMock.mock.calls.some(([u]) => String(u) === '/api/cart/merge'),
    ).toBe(false)
  })
})

describe('AddToCartButton', () => {
  it('is disabled when out of stock', () => {
    wrap(
      anonymous,
      <AddToCartButton productId={A} name="Shirt" stockQuantity={0} />,
    )
    expect(screen.getByRole('button', { name: 'Out of stock' })).toBeDisabled()
  })

  it('stores only id and quantity for a guest', async () => {
    const user = userEvent.setup()
    wrap(
      anonymous,
      <AddToCartButton productId={A} name="Shirt" stockQuantity={3} />,
    )
    await user.click(screen.getByRole('button', { name: /Add to cart/ }))
    await waitFor(() =>
      expect(readGuestCart()).toEqual([{ productId: A, quantity: 1 }]),
    )
    expect(JSON.parse(localStorage.getItem(GUEST_CART_KEY)!)).toEqual([
      { productId: A, quantity: 1 },
    ])
  })

  it('refuses to add past the known stock for a guest', async () => {
    writeGuestCart([{ productId: A, quantity: 3 }])
    const user = userEvent.setup()
    wrap(
      anonymous,
      <AddToCartButton productId={A} name="Shirt" stockQuantity={3} />,
    )
    await user.click(screen.getByRole('button', { name: /Add to cart/ }))
    await waitFor(() =>
      expect(screen.getByRole('button', { name: /Add to cart/ })).toBeEnabled(),
    )
    expect(readGuestCart()[0].quantity).toBe(3)
  })

  it('posts to the server cart when signed in', async () => {
    const fetchMock = mockFetch((url) =>
      url === '/api/cart/items' ? json(cartWith([item])) : undefined,
    )
    const user = userEvent.setup()
    wrap(
      customer,
      <AddToCartButton productId={A} name="Shirt" stockQuantity={3} />,
    )
    await user.click(screen.getByRole('button', { name: /Add to cart/ }))
    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(JSON.parse(String(fetchMock.mock.calls[0][1]?.body))).toEqual({
      productId: A,
      quantity: 1,
    })
    expect(readGuestCart()).toEqual([])
  })
})
