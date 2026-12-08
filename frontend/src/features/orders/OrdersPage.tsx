import { Link, useSearchParams } from 'react-router-dom'
import { Skeleton } from '@/components/ui/skeleton'
import { Button } from '@/components/ui/button'
import { Pagination } from '@/features/catalog/components/Pagination'
import { Price } from '@/features/catalog/components/Price'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { formatDate } from '@/lib/format'
import { useOrders } from './api/ordersApi'
import { OrderStatusBadge } from './components/OrderStatusBadge'
import { orderNumber } from './types'

export default function OrdersPage() {
  useDocumentTitle('Your orders')
  const [searchParams, setSearchParams] = useSearchParams()
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const { data, isPending, isError, refetch } = useOrders(page)

  let body
  if (isError && !data) body = <ErrorState onRetry={() => void refetch()} />
  else if (isPending)
    body = (
      <div
        className="space-y-3"
        role="status"
        aria-busy="true"
        aria-label="Loading orders"
      >
        {[0, 1, 2].map((i) => (
          <Skeleton key={i} className="h-20 w-full" />
        ))}
      </div>
    )
  else if (data.items.length === 0)
    body = (
      <div className="rounded-lg border border-dashed border-border py-12 text-center">
        <p className="font-semibold">You have no orders yet</p>
        <Button asChild className="mt-4">
          <Link to="/products">Browse products</Link>
        </Button>
      </div>
    )
  else {
    const pageCount = Math.ceil(Number(data.totalCount) / Number(data.pageSize))
    body = (
      <>
        <ul className="divide-y divide-border rounded-lg border border-border">
          {data.items.map((order) => (
            <li key={order.id}>
              <Link
                to={`/orders/${order.id}`}
                className="flex items-center justify-between gap-4 p-4 hover:bg-bg-surface"
              >
                <div className="min-w-0 space-y-1">
                  <p className="font-semibold">Order {orderNumber(order.id)}</p>
                  <p className="text-sm text-muted-foreground">
                    {formatDate(order.createdAt)}
                  </p>
                </div>
                <div className="flex shrink-0 flex-col items-end gap-1">
                  <Price value={order.total} />
                  <OrderStatusBadge status={order.status} />
                </div>
              </Link>
            </li>
          ))}
        </ul>
        <Pagination
          page={page}
          pageCount={pageCount}
          onPageChange={(next) =>
            setSearchParams(next > 1 ? { page: String(next) } : {})
          }
        />
      </>
    )
  }

  return (
    <div className="space-y-6">
      <h1 className="text-3xl">Your orders</h1>
      {body}
    </div>
  )
}
