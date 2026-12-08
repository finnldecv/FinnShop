import { Link, useParams } from 'react-router-dom'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { OrderView } from '@/features/orders/components/OrderView'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import { useAdminOrder } from '../api/adminApi'
import { StatusControl } from './StatusControl'

export default function AdminOrderDetailPage() {
  useDocumentTitle('Admin: Order details')
  const { id } = useParams()
  const { data: order, isPending, isError, error, refetch } = useAdminOrder(id)

  if (isError && error instanceof ApiError && error.status === 404)
    return (
      <div className="rounded-lg border border-dashed border-border py-12 text-center">
        <p className="font-semibold">Order not found</p>
        <Link
          to="/admin/orders"
          className="mt-2 inline-block text-primary underline"
        >
          Back to orders
        </Link>
      </div>
    )
  if (isError) return <ErrorState onRetry={() => void refetch()} />
  if (isPending)
    return (
      <div
        className="space-y-4"
        role="status"
        aria-busy="true"
        aria-label="Loading order"
      >
        <Skeleton className="h-9 w-1/3" />
        <Skeleton className="h-48 w-full" />
      </div>
    )

  return (
    <div className="space-y-6">
      <Link to="/admin/orders" className="text-sm text-primary underline">
        ← All orders
      </Link>
      <div className="grid gap-4 md:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="text-lg">Status</CardTitle>
          </CardHeader>
          <CardContent>
            <StatusControl orderId={order.id} status={order.status} />
          </CardContent>
        </Card>
        <Card>
          <CardHeader>
            <CardTitle className="text-lg">Customer</CardTitle>
          </CardHeader>
          <CardContent className="text-sm">
            <p className="font-semibold">{order.customer.fullName}</p>
            <p className="text-muted-foreground">{order.customer.email}</p>
          </CardContent>
        </Card>
      </div>
      <OrderView order={order} />
    </div>
  )
}
