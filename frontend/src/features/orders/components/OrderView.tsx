import { CheckCircle2 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Price } from '@/features/catalog/components/Price'
import { formatDate } from '@/lib/format'
import { orderNumber, type Order } from '../types'
import { OrderStatusBadge } from './OrderStatusBadge'

export function OrderView({
  order,
  confirmation = false,
}: {
  order: Order
  confirmation?: boolean
}) {
  const address = order.shippingAddress
  return (
    <div className="space-y-6">
      {confirmation && (
        <div
          role="status"
          className="flex items-start gap-3 rounded-lg border border-border bg-bg-surface p-4"
        >
          <CheckCircle2
            className="mt-0.5 h-5 w-5 shrink-0 text-state-success"
            aria-hidden="true"
          />
          <div>
            <p className="font-semibold">Thank you, your order is placed</p>
            <p className="text-sm text-muted-foreground">
              Order {orderNumber(order.id)} is paid.{' '}
              <Link to="/orders" className="text-primary underline">
                View all orders
              </Link>
            </p>
          </div>
        </div>
      )}

      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-3xl">Order {orderNumber(order.id)}</h1>
        <OrderStatusBadge status={order.status} />
      </div>
      <p className="-mt-3 text-sm text-muted-foreground">
        Placed on {formatDate(order.createdAt)}
      </p>

      <div className="grid items-start gap-6 lg:grid-cols-[1fr_20rem]">
        <Card>
          <CardHeader>
            <CardTitle className="text-lg">Items</CardTitle>
          </CardHeader>
          <CardContent>
            <ul className="divide-y divide-border">
              {order.items.map((item) => (
                <li
                  key={item.productId}
                  className="flex justify-between gap-4 py-3"
                >
                  <div className="min-w-0">
                    <p className="font-semibold">{item.productName}</p>
                    <p className="text-sm text-muted-foreground">
                      {Number(item.quantity)} ×{' '}
                      <Price value={item.unitPrice} className="font-normal" />
                    </p>
                  </div>
                  <Price value={item.lineTotal} />
                </li>
              ))}
            </ul>
            <div className="mt-2 flex justify-between border-t border-border pt-3">
              <span className="font-semibold">Total</span>
              <Price value={order.total} />
            </div>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="text-lg">Shipping address</CardTitle>
          </CardHeader>
          <CardContent>
            <address className="space-y-0.5 text-sm not-italic">
              <p className="font-semibold">{address.fullName}</p>
              <p>{address.line1}</p>
              {address.line2 && <p>{address.line2}</p>}
              <p>
                {address.postalCode} {address.city}
              </p>
              <p>{address.country}</p>
            </address>
          </CardContent>
        </Card>
      </div>
    </div>
  )
}
