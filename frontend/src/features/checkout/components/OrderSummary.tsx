import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Price } from '@/features/catalog/components/Price'
import type { Cart } from '@/features/cart/types'

export function OrderSummary({ cart }: { cart: Cart }) {
  const count = Number(cart.itemCount)
  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-lg">Order summary</CardTitle>
      </CardHeader>
      <CardContent className="space-y-3">
        <ul className="divide-y divide-border">
          {cart.items.map((item) => (
            <li
              key={item.productId}
              className="flex justify-between gap-3 py-2 text-sm"
            >
              <span className="min-w-0">
                {item.name}{' '}
                <span className="text-muted-foreground">
                  × {Number(item.quantity)}
                </span>
                {!item.isAvailable && (
                  <span className="block text-state-warning">Unavailable</span>
                )}
              </span>
              {item.isAvailable && <Price value={item.lineTotal} />}
            </li>
          ))}
        </ul>
        <div className="flex justify-between border-t border-border pt-3 text-sm">
          <span className="text-muted-foreground">
            Subtotal ({count} {count === 1 ? 'item' : 'items'})
          </span>
          <Price value={cart.subtotal} />
        </div>
      </CardContent>
    </Card>
  )
}
