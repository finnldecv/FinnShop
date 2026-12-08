import { Button } from '@/components/ui/button'
import {
  Card,
  CardContent,
  CardFooter,
  CardHeader,
  CardTitle,
} from '@/components/ui/card'
import { Price } from '@/features/catalog/components/Price'
import type { Cart } from '../types'

export function CartSummary({
  cart,
  hasUnavailable,
  onCheckout,
}: {
  cart: Cart
  hasUnavailable: boolean
  onCheckout: () => void
}) {
  const count = Number(cart.itemCount)
  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-lg">Order summary</CardTitle>
      </CardHeader>
      <CardContent className="space-y-2">
        <div className="flex justify-between text-sm text-muted-foreground">
          <span>
            Subtotal ({count} {count === 1 ? 'item' : 'items'})
          </span>
          <Price value={cart.subtotal} className="text-foreground" />
        </div>
        <p className="text-xs text-muted-foreground">
          Shipping and taxes are shown at checkout.
        </p>
        {hasUnavailable && (
          <p className="text-sm text-state-warning">
            Remove unavailable items to continue.
          </p>
        )}
      </CardContent>
      <CardFooter>
        <Button
          className="w-full"
          disabled={hasUnavailable || count === 0}
          onClick={onCheckout}
        >
          Proceed to checkout
        </Button>
      </CardFooter>
    </Card>
  )
}
