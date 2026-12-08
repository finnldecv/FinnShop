import {
  clearGuestCart,
  GUEST_CART_KEY,
  parseGuestCart,
  readGuestCart,
  withAdded,
  withoutLine,
  withQuantity,
  writeGuestCart,
} from './guestCartStorage'

const A = '11111111-1111-4111-8111-111111111111'
const B = '22222222-2222-4222-8222-222222222222'

beforeEach(() => localStorage.clear())

describe('guest cart storage', () => {
  it('reads an empty cart when nothing is stored', () => {
    expect(readGuestCart()).toEqual([])
  })

  it('round-trips lines', () => {
    writeGuestCart([{ productId: A, quantity: 2 }])
    expect(readGuestCart()).toEqual([{ productId: A, quantity: 2 }])
  })

  it('treats corrupted data as an empty cart', () => {
    localStorage.setItem(GUEST_CART_KEY, '{not json')
    expect(readGuestCart()).toEqual([])
    localStorage.setItem(GUEST_CART_KEY, '{"a":1}')
    expect(readGuestCart()).toEqual([])
  })

  it('drops malformed lines and merges duplicates, capping at 99', () => {
    const raw = JSON.stringify([
      { productId: A, quantity: 60 },
      { productId: A.toUpperCase(), quantity: 60 },
      { productId: 'nope', quantity: 1 },
      { productId: B, quantity: 0 },
      { productId: B, quantity: 1.5 },
      { productId: B, quantity: '3' },
      null,
    ])
    expect(parseGuestCart(raw)).toEqual([{ productId: A, quantity: 99 }])
  })

  it('removes the key when cleared', () => {
    writeGuestCart([{ productId: A, quantity: 1 }])
    clearGuestCart()
    expect(localStorage.getItem(GUEST_CART_KEY)).toBeNull()
  })

  it('does not throw when storage is unavailable', () => {
    const spy = vi
      .spyOn(Storage.prototype, 'getItem')
      .mockImplementation(() => {
        throw new Error('blocked')
      })
    expect(readGuestCart()).toEqual([])
    spy.mockRestore()
  })

  it('adds, updates and removes lines without mutating the input', () => {
    const start = [{ productId: A, quantity: 1 }]
    expect(withAdded(start, A, 2)).toEqual([{ productId: A, quantity: 3 }])
    expect(withAdded(start, B, 1)).toHaveLength(2)
    expect(withQuantity(start, A, 5)).toEqual([{ productId: A, quantity: 5 }])
    expect(withoutLine(start, A)).toEqual([])
    expect(start).toEqual([{ productId: A, quantity: 1 }])
  })
})
