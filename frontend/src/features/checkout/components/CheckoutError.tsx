import { Link } from 'react-router-dom'
import { ApiError } from '@/lib/api'

interface Shortage {
  productId: string
  productName: string
  requested: number
  available: number
}

function shortagesOf(error: ApiError): Shortage[] {
  const products = error.problem.products
  return Array.isArray(products) ? (products as Shortage[]) : []
}

const CART_LINK_CODES = [
  'insufficient_stock',
  'items_unavailable',
  'empty_cart',
]

/** The form-level message for a failed order, with a way forward. */
export function CheckoutError({ error }: { error: unknown }) {
  if (!(error instanceof ApiError))
    return (
      <p role="alert" className="text-sm text-state-error">
        Something went wrong. Please try again.
      </p>
    )

  const shortages = shortagesOf(error)
  const toCart = error.code && CART_LINK_CODES.includes(error.code)
  return (
    <div role="alert" className="space-y-2 text-sm text-state-error">
      <p>{error.message}</p>
      {shortages.length > 0 && (
        <ul className="list-disc pl-5">
          {shortages.map((s) => (
            <li key={s.productId}>
              {s.productName}: you asked for {s.requested}, only {s.available}{' '}
              available
            </li>
          ))}
        </ul>
      )}
      {toCart && (
        <Link to="/cart" className="inline-block text-primary underline">
          Review your cart
        </Link>
      )}
    </div>
  )
}
