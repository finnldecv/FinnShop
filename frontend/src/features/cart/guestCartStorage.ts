export interface GuestCartLine {
  productId: string
  quantity: number
}

export const GUEST_CART_KEY = 'finnshop.guestCart'
export const MAX_QUANTITY = 99
export const MAX_LINES = 100

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const listeners = new Set<() => void>()

function notify() {
  listeners.forEach((listener) => listener())
}

/** Another tab changed the cart. */
if (typeof window !== 'undefined')
  window.addEventListener('storage', (event) => {
    if (event.key === GUEST_CART_KEY || event.key === null) notify()
  })

export function subscribeGuestCart(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

/** The raw stored text. A string (or null) is a stable snapshot for React. */
export function getGuestCartRaw(): string | null {
  try {
    return localStorage.getItem(GUEST_CART_KEY)
  } catch {
    return null // storage blocked
  }
}

/** Turns stored text into clean lines. Anything malformed is dropped. */
export function parseGuestCart(raw: string | null): GuestCartLine[] {
  if (!raw) return []
  let data: unknown
  try {
    data = JSON.parse(raw)
  } catch {
    return []
  }
  if (!Array.isArray(data)) return []

  const merged = new Map<string, number>()
  for (const entry of data) {
    if (typeof entry !== 'object' || entry === null) continue
    const { productId, quantity } = entry as Record<string, unknown>
    if (typeof productId !== 'string' || !UUID.test(productId)) continue
    if (
      typeof quantity !== 'number' ||
      !Number.isInteger(quantity) ||
      quantity < 1
    )
      continue
    const id = productId.toLowerCase()
    merged.set(id, Math.min(MAX_QUANTITY, (merged.get(id) ?? 0) + quantity))
  }
  return [...merged]
    .slice(0, MAX_LINES)
    .map(([productId, quantity]) => ({ productId, quantity }))
}

export function readGuestCart(): GuestCartLine[] {
  return parseGuestCart(getGuestCartRaw())
}

export function writeGuestCart(lines: GuestCartLine[]) {
  try {
    if (lines.length === 0) localStorage.removeItem(GUEST_CART_KEY)
    else localStorage.setItem(GUEST_CART_KEY, JSON.stringify(lines))
  } catch {
    // Storage full or blocked: the cart simply is not kept.
  }
  notify()
}

export function clearGuestCart() {
  writeGuestCart([])
}

// Pure helpers; each returns a new list.

export function withAdded(
  lines: GuestCartLine[],
  productId: string,
  quantity: number,
): GuestCartLine[] {
  const id = productId.toLowerCase()
  const existing = lines.find((line) => line.productId === id)
  if (!existing) return [...lines, { productId: id, quantity }]
  return lines.map((line) =>
    line.productId === id
      ? { ...line, quantity: line.quantity + quantity }
      : line,
  )
}

export function withQuantity(
  lines: GuestCartLine[],
  productId: string,
  quantity: number,
): GuestCartLine[] {
  const id = productId.toLowerCase()
  return lines.map((line) =>
    line.productId === id ? { ...line, quantity } : line,
  )
}

export function withoutLine(
  lines: GuestCartLine[],
  productId: string,
): GuestCartLine[] {
  const id = productId.toLowerCase()
  return lines.filter((line) => line.productId !== id)
}
